using MongoDB.Driver;

namespace CoachTracker.Middleware;

/// <summary>Bắt mọi lỗi chưa xử lý và trả JSON { message } cho Frontend.</summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (UnauthorizedAccessException ex)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, ex.Message);
        }
        catch (ArgumentException ex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, "Dữ liệu bị trùng (mã Job hoặc ô lịch đã tồn tại).");
        }
        catch (MongoBulkWriteException ex) when (ex.WriteErrors.Any(e => e.Category == ServerErrorCategory.DuplicateKey))
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, "Dữ liệu bị trùng (ô lịch đã tồn tại).");
        }
        catch (MongoAuthenticationException ex)
        {
            _logger.LogError(ex, "Sai tài khoản/mật khẩu MongoDB");
            await WriteAsync(context, StatusCodes.Status503ServiceUnavailable,
                "MongoDB từ chối đăng nhập: kiểm tra user/mật khẩu trong appsettings.Development.json.");
        }
        catch (Exception ex) when (ex is TimeoutException || ex is MongoConnectionException)
        {
            _logger.LogError(ex, "Mất kết nối MongoDB");
            await WriteAsync(context, StatusCodes.Status503ServiceUnavailable,
                "Không kết nối được MongoDB Atlas. Kiểm tra Internet, mật khẩu và Network Access (IP whitelist) trên Atlas.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi không xử lý được");
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "Lỗi máy chủ: " + ex.Message);
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, string message)
    {
        if (context.Response.HasStarted) return;
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsJsonAsync(new { message });
    }
}
