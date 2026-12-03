using CoachTracker.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace CoachTracker.Data;

/// <summary>
/// Chạy 1 lần khi khởi động: kiểm tra kết nối MongoDB và tạo index.
/// Không tạo dữ liệu mẫu — mọi dữ liệu do người dùng nhập qua giao diện.
/// </summary>
public static class MongoDbInitializer
{
    public static async Task InitializeAsync(MongoDbContext context, ILogger logger)
    {
        if (context.ConnectionString.Contains("<db_password>"))
        {
            logger.LogError("Chưa thay <db_password> trong appsettings.Development.json bằng mật khẩu thật của user MongoDB Atlas.");
            return;
        }

        try
        {
            await context.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));
            logger.LogInformation("Đã kết nối MongoDB, database: {Database}", context.DatabaseName);
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "KHÔNG kết nối được MongoDB Atlas. Kiểm tra mật khẩu trong appsettings.Development.json và Network Access (IP whitelist) trên Atlas. " +
                "API sẽ trả lỗi 503 cho tới khi kết nối được.");
            return;
        }

        // Index cũ (trước khi có tài khoản) chặn 2 tài khoản dùng cùng mã Job / cùng ô lịch -> xóa đi
        await DropIndexIfExists(context.Jobs, "ux_job_code", logger);
        await DropIndexIfExists(context.WeeklySlots, "ux_weekly_day_session_slot", logger);
        await DropIndexIfExists(context.MonthlyCells, "ux_monthly_date_session_slot", logger);
        await DropIndexIfExists(context.MonthlyCells, "ix_monthly_monthkey", logger);
        await DropIndexIfExists(context.MonthlyCells, "ix_monthly_jobcode", logger);
        await DropIndexIfExists(context.Payments, "ix_payment_monthkey", logger);
        await DropIndexIfExists(context.Payments, "ix_payment_job_date", logger);
        await DropIndexIfExists(context.JobClosings, "ux_jobclosing_month_job", logger);
        await DropIndexIfExists(context.MonthClosings, "ux_closing_monthkey", logger);

        try
        {
            await context.Users.Indexes.CreateOneAsync(new CreateIndexModel<User>(
                Builders<User>.IndexKeys.Ascending(u => u.Username),
                new CreateIndexOptions { Unique = true, Name = "ux_user_username" }));

            await context.Jobs.Indexes.CreateOneAsync(new CreateIndexModel<Job>(
                Builders<Job>.IndexKeys.Ascending(j => j.UserId).Ascending(j => j.Code),
                new CreateIndexOptions { Unique = true, Name = "ux_job_user_code" }));

            await context.WeeklySlots.Indexes.CreateOneAsync(new CreateIndexModel<WeeklySlot>(
                Builders<WeeklySlot>.IndexKeys
                    .Ascending(w => w.UserId)
                    .Ascending(w => w.DayOfWeekIndex)
                    .Ascending(w => w.Session)
                    .Ascending(w => w.SlotIndex),
                new CreateIndexOptions { Unique = true, Name = "ux_weekly_user_day_session_slot" }));

            await context.MonthlyCells.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<MonthlyCell>(
                    Builders<MonthlyCell>.IndexKeys
                        .Ascending(m => m.UserId)
                        .Ascending(m => m.Date)
                        .Ascending(m => m.Session)
                        .Ascending(m => m.SlotIndex),
                    new CreateIndexOptions { Unique = true, Name = "ux_monthly_user_date_session_slot" }),
                new CreateIndexModel<MonthlyCell>(
                    Builders<MonthlyCell>.IndexKeys.Ascending(m => m.UserId).Ascending(m => m.MonthKey),
                    new CreateIndexOptions { Name = "ix_monthly_user_monthkey" }),
                new CreateIndexModel<MonthlyCell>(
                    Builders<MonthlyCell>.IndexKeys.Ascending(m => m.UserId).Ascending(m => m.JobCode),
                    new CreateIndexOptions { Name = "ix_monthly_user_jobcode" })
            });

            await context.Payments.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Payment>(
                    Builders<Payment>.IndexKeys.Ascending(p => p.UserId).Ascending(p => p.MonthKey),
                    new CreateIndexOptions { Name = "ix_payment_user_monthkey" }),
                new CreateIndexModel<Payment>(
                    Builders<Payment>.IndexKeys.Ascending(p => p.UserId).Ascending(p => p.JobCode).Ascending(p => p.Date),
                    new CreateIndexOptions { Name = "ix_payment_user_job_date" })
            });

            await context.JobClosings.Indexes.CreateOneAsync(new CreateIndexModel<JobClosing>(
                Builders<JobClosing>.IndexKeys.Ascending(c => c.UserId).Ascending(c => c.MonthKey).Ascending(c => c.JobCode),
                new CreateIndexOptions { Unique = true, Name = "ux_jobclosing_user_month_job" }));

            await context.MonthClosings.Indexes.CreateOneAsync(new CreateIndexModel<MonthClosing>(
                Builders<MonthClosing>.IndexKeys.Ascending(c => c.UserId).Ascending(c => c.MonthKey),
                new CreateIndexOptions { Unique = true, Name = "ux_closing_user_monthkey" }));
        }
        catch (Exception ex)
        {
            // Thường do dữ liệu cũ đang bị trùng khóa — app vẫn chạy được, chỉ thiếu index
            logger.LogWarning(ex, "Không tạo được index MongoDB (có thể dữ liệu cũ bị trùng).");
        }

        // Thông báo đẩy: mỗi thiết bị 1 dòng; nhật ký đã gửi tự xóa sau 10 ngày
        try
        {
            await context.PushDevices.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<PushDevice>(Builders<PushDevice>.IndexKeys.Ascending(d => d.Endpoint),
                    new CreateIndexOptions { Unique = true, Name = "ux_push_endpoint" }),
                new CreateIndexModel<PushDevice>(Builders<PushDevice>.IndexKeys.Ascending(d => d.UserId),
                    new CreateIndexOptions { Name = "ix_push_user" })
            });
            await context.NotificationLogs.Indexes.CreateOneAsync(new CreateIndexModel<NotificationLog>(
                Builders<NotificationLog>.IndexKeys.Ascending(l => l.CreatedAt),
                new CreateIndexOptions { ExpireAfter = TimeSpan.FromDays(10), Name = "ttl_notification_log" }));
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không tạo được index cho phần thông báo.");
        }
    }

    private static async Task DropIndexIfExists<T>(IMongoCollection<T> collection, string name, ILogger logger)
    {
        try
        {
            using var cursor = await collection.Indexes.ListAsync();
            var indexes = await cursor.ToListAsync();
            if (indexes.Any(i => i.GetValue("name", "").AsString == name))
            {
                await collection.Indexes.DropOneAsync(name);
                logger.LogInformation("Đã xóa index cũ {Index}", name);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Không xóa được index cũ {Index}", name);
        }
    }
}
