using System.Text;
using CoachTracker.Auth;
using CoachTracker.Configurations;
using CoachTracker.Data;
using CoachTracker.Middleware;
using CoachTracker.Repositories;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services;
using CoachTracker.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Chạy trên máy: cổng 5000, nhận kết nối cả từ điện thoại cùng wifi.
// Chạy trên server (Render...): server tự cấp cổng qua biến môi trường PORT.
var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// 1. Đăng ký Controllers & Swagger
builder.Services.AddControllers(options =>
{
    // Không tự coi mọi chuỗi non-nullable là [Required]; validation khai báo rõ trong DTO/Model
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 2. Đăng ký cấu hình MongoDB, Data, Repository và Service (theo interface)
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDbSettings"));
builder.Services.AddSingleton<MongoDbContext>();

// 2a. Đăng nhập bằng token (JWT). Mọi API đều yêu cầu đăng nhập, trừ đăng ký / đăng nhập / health.
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
jwtSettings.Key = JwtSettings.LoadOrCreateKey(jwtSettings.Key, builder.Environment.ContentRootPath);
builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };
        // Trả JSON { message } thay vì 401 rỗng để Frontend hiện thông báo
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(new { message = "Phiên đăng nhập đã hết hạn, hãy đăng nhập lại." });
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IJobRepository, JobRepository>();
builder.Services.AddScoped<IWeeklySlotRepository, WeeklySlotRepository>();
builder.Services.AddScoped<IMonthlyCellRepository, MonthlyCellRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IMonthClosingRepository, MonthClosingRepository>();
builder.Services.AddScoped<IJobClosingRepository, JobClosingRepository>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IJobService, JobService>();
builder.Services.AddScoped<IWeeklyScheduleService, WeeklyScheduleService>();
builder.Services.AddScoped<IMonthlyAttendanceService, MonthlyAttendanceService>();
builder.Services.AddScoped<IPayrollService, PayrollService>();
builder.Services.AddScoped<IStatsService, StatsService>();

// Thông báo đẩy về điện thoại: 5h sáng + trước mỗi ca (chạy nền mỗi phút)
builder.Services.AddSingleton<PushService>();
builder.Services.AddHostedService<PushWorker>();

// Giữ server Render gói Free không ngủ: tự gọi chính nó mỗi 12 phút (KeepAlive:IntervalMinutes)
builder.Services.AddHttpClient("keepalive");
builder.Services.AddHostedService<KeepAliveWorker>();

// 3. Mở CORS toàn bộ để Frontend chạy qua Live Server (cổng 5500) gọi sang cổng 5000 thoải mái
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// 4. Kiểm tra kết nối MongoDB và tạo index (KHÔNG tạo dữ liệu mẫu)
{
    var context = app.Services.GetRequiredService<MongoDbContext>();
    await MongoDbInitializer.InitializeAsync(context, app.Logger);
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("AllowFrontend");
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    message = "Backend C# (.NET 8 + MongoDB) dang chay tai http://localhost:5000",
    swagger = "http://localhost:5000/swagger"
})).AllowAnonymous();

// Kiểm tra nhanh kết nối MongoDB: GET http://localhost:5000/api/health
app.MapGet("/api/health", async (MongoDbContext db) =>
{
    try
    {
        await db.Database.RunCommandAsync<MongoDB.Bson.BsonDocument>(new MongoDB.Bson.BsonDocument("ping", 1));
        return Results.Ok(new { status = "ok", database = db.DatabaseName });
    }
    catch (Exception ex)
    {
        return Results.Json(new { status = "error", message = "Không kết nối được MongoDB: " + ex.Message },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

// In địa chỉ để mở trên điện thoại (điện thoại phải dùng chung wifi với máy này)
try
{
    var lanIps = System.Net.Dns.GetHostAddresses(System.Net.Dns.GetHostName())
        .Where(a => a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(a));
    foreach (var ip in lanIps)
        app.Logger.LogInformation("Mở trên điện thoại (cùng wifi): http://{Ip}:3000", ip);
}
catch { /* không lấy được IP thì bỏ qua */ }

app.Run();
