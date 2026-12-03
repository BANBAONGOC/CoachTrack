namespace CoachTracker.Services;

/// <summary>
/// Giữ server Render (gói Free) không ngủ: cứ 12 phút tự gọi vào địa chỉ công khai của chính nó.
/// Render cho service ngủ khi 15 phút không có request nào tới, nên 12 phút là an toàn.
/// Lời gọi đi vào /api/push/tick nên đồng thời kiểm tra & gửi thông báo tới hạn.
/// Chỉ chạy trên Render (có biến RENDER_EXTERNAL_URL) hoặc khi khai báo KeepAlive:Url; chạy trên máy thì bỏ qua.
/// </summary>
public class KeepAliveWorker : BackgroundService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly IConfiguration _config;
    private readonly ILogger<KeepAliveWorker> _logger;

    public KeepAliveWorker(IHttpClientFactory httpFactory, IConfiguration config, ILogger<KeepAliveWorker> logger)
    {
        _httpFactory = httpFactory;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var baseUrl = _config["KeepAlive:Url"] ?? Environment.GetEnvironmentVariable("RENDER_EXTERNAL_URL");
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogInformation("KeepAlive: không chạy trên Render nên không tự gọi giữ thức.");
            return;
        }
        var minutes = Math.Clamp(_config.GetValue("KeepAlive:IntervalMinutes", 12), 1, 14);
        var url = baseUrl.TrimEnd('/') + "/api/push/tick";
        _logger.LogInformation("KeepAlive: cứ {Minutes} phút gọi {Url} để server không ngủ", minutes, url);

        var client = _httpFactory.CreateClient("keepalive");
        client.Timeout = TimeSpan.FromSeconds(60);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(minutes));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var res = await client.GetAsync(url, stoppingToken);
                if (!res.IsSuccessStatusCode)
                    _logger.LogWarning("KeepAlive: gọi {Url} trả về {Status}", url, (int)res.StatusCode);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "KeepAlive: không gọi được {Url}", url);
            }
        }
    }
}
