namespace CoachTracker.Services;

/// <summary>Chạy nền: mỗi phút kiểm tra và gửi các thông báo tới hạn.</summary>
public class PushWorker : BackgroundService
{
    private readonly PushService _push;
    private readonly ILogger<PushWorker> _logger;

    public PushWorker(PushService push, ILogger<PushWorker> logger)
    {
        _push = push;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);   // đợi app khởi động xong
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                var sent = await _push.RunDueAsync(stoppingToken);
                if (sent > 0) _logger.LogInformation("Đã gửi {Count} thông báo", sent);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { _logger.LogWarning(ex, "Lỗi khi gửi thông báo định kỳ"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
