using System.Globalization;
using System.Net;
using System.Text.Json;
using CoachTracker.Data;
using CoachTracker.DTOs.Requests;
using CoachTracker.Helpers;
using CoachTracker.Models;
using MongoDB.Driver;
using WebPush;

namespace CoachTracker.Services;

/// <summary>
/// Gửi thông báo đẩy về điện thoại:
///  - 5h sáng: lịch dạy hôm nay (+ nhắc ca cũ chưa chấm công)
///  - trước mỗi ca (mặc định 60 phút)
/// Chạy định kỳ mỗi phút (PushWorker) và mỗi lần có ai gọi GET /api/push/tick.
/// </summary>
public class PushService
{
    public const int MorningHour = 5;          // bắt đầu gửi lịch buổi sáng lúc 5h
    public const int MorningLastHour = 10;     // server ngủ quá lâu thì sau 10h59 không gửi lịch sáng nữa

    private static readonly string[] DayNames = { "Chủ nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

    private readonly MongoDbContext _db;
    private readonly ILogger<PushService> _logger;
    private readonly WebPushClient _client = new();
    private readonly SemaphoreSlim _runLock = new(1, 1);
    private VapidDetails? _vapid;

    public PushService(MongoDbContext db, ILogger<PushService> logger)
    {
        _db = db;
        _logger = logger;
    }

    // ---------- Khóa VAPID: tạo 1 lần, lưu trong MongoDB nên deploy lại không mất ----------
    public async Task<VapidDetails> GetVapidAsync()
    {
        if (_vapid != null) return _vapid;
        var cfg = await _db.AppConfigs.Find(c => c.Id == "vapid").FirstOrDefaultAsync();
        if (cfg == null)
        {
            var keys = VapidHelper.GenerateVapidKeys();
            cfg = new AppConfig { Id = "vapid", PublicKey = keys.PublicKey, PrivateKey = keys.PrivateKey };
            try { await _db.AppConfigs.InsertOneAsync(cfg); }
            catch (MongoWriteException) { cfg = await _db.AppConfigs.Find(c => c.Id == "vapid").FirstAsync(); }
        }
        _vapid = new VapidDetails("mailto:coachtracker@example.com", cfg.PublicKey, cfg.PrivateKey);
        return _vapid;
    }

    // ---------- Thiết bị & cài đặt ----------
    public async Task SubscribeAsync(string userId, PushSubscribeRequest req)
    {
        if (!req.Endpoint.StartsWith("https://"))
            throw new ArgumentException("Địa chỉ nhận thông báo không hợp lệ");
        var update = Builders<PushDevice>.Update
            .Set(d => d.UserId, userId)
            .Set(d => d.P256dh, req.Keys.P256dh)
            .Set(d => d.Auth, req.Keys.Auth)
            .Set(d => d.DeviceName, (req.DeviceName ?? "").Trim())
            .SetOnInsert(d => d.CreatedAt, DateTime.UtcNow);
        await _db.PushDevices.UpdateOneAsync(d => d.Endpoint == req.Endpoint, update, new UpdateOptions { IsUpsert = true });
    }

    public async Task UnsubscribeAsync(string userId, string endpoint)
    {
        await _db.PushDevices.DeleteOneAsync(d => d.Endpoint == endpoint && d.UserId == userId);
    }

    public async Task<long> CountDevicesAsync(string userId)
    {
        return await _db.PushDevices.CountDocumentsAsync(d => d.UserId == userId);
    }

    public async Task<PushSettings> GetSettingsAsync(string userId)
    {
        return await _db.PushSettings.Find(s => s.UserId == userId).FirstOrDefaultAsync()
               ?? new PushSettings { UserId = userId };
    }

    public async Task<PushSettings> SaveSettingsAsync(string userId, PushSettingsRequest req)
    {
        var s = new PushSettings { UserId = userId, Morning = req.Morning, BeforeShift = req.BeforeShift, BeforeMinutes = req.BeforeMinutes };
        await _db.PushSettings.ReplaceOneAsync(x => x.UserId == userId, s, new ReplaceOptions { IsUpsert = true });
        return s;
    }

    // ---------- Gửi ----------
    /// <summary>Gửi tới mọi thiết bị của tài khoản. Trả về số thiết bị nhận được.</summary>
    public async Task<int> SendToUserAsync(string userId, string title, string body, string tag, string url)
    {
        var devices = await _db.PushDevices.Find(d => d.UserId == userId).ToListAsync();
        if (devices.Count == 0) return 0;
        var vapid = await GetVapidAsync();
        var payload = JsonSerializer.Serialize(new { title, body, tag, url });
        int ok = 0;
        foreach (var d in devices)
        {
            try
            {
                await _client.SendNotificationAsync(new PushSubscription(d.Endpoint, d.P256dh, d.Auth), payload, vapid);
                ok++;
            }
            catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // Thiết bị đã gỡ app / tắt thông báo -> xóa
                await _db.PushDevices.DeleteOneAsync(x => x.Id == d.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gửi thông báo thất bại tới 1 thiết bị của {User}", userId);
            }
        }
        return ok;
    }

    public Task<int> SendTestAsync(string userId)
    {
        var now = VnTime.Now;
        return SendToUserAsync(userId, "✅ Thông báo đã hoạt động",
            $"Bạn sẽ nhận lịch dạy lúc {MorningHour}h sáng và lời nhắc trước mỗi ca. (Gửi thử lúc {now:HH:mm})",
            "test", "./?tab=monthly");
    }

    /// <summary>Ghi nhật ký; trả về false nếu thông báo này đã gửi rồi.</summary>
    private async Task<bool> MarkOnceAsync(string key)
    {
        try
        {
            await _db.NotificationLogs.InsertOneAsync(new NotificationLog { Key = key });
            return true;
        }
        catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    /// <summary>Kiểm tra & gửi các thông báo tới hạn. Gọi nhiều lần cũng không gửi trùng.</summary>
    public async Task<int> RunDueAsync(CancellationToken ct = default)
    {
        if (!await _runLock.WaitAsync(0, ct)) return 0;   // đang chạy thì bỏ qua
        try
        {
            var now = VnTime.Now;
            var today = now.ToString("yyyy-MM-dd");
            var userIds = await (await _db.PushDevices.DistinctAsync(d => d.UserId, FilterDefinition<PushDevice>.Empty, cancellationToken: ct)).ToListAsync(ct);
            int sent = 0;
            foreach (var userId in userIds)
            {
                try { sent += await RunForUserAsync(userId, now, today); }
                catch (Exception ex) { _logger.LogWarning(ex, "Lỗi khi xử lý thông báo của {User}", userId); }
            }
            return sent;
        }
        finally
        {
            _runLock.Release();
        }
    }

    private async Task<int> RunForUserAsync(string userId, DateTime now, string today)
    {
        var settings = await GetSettingsAsync(userId);
        if (!settings.Morning && !settings.BeforeShift) return 0;

        var jobs = (await _db.Jobs.Find(j => j.UserId == userId).ToListAsync()).ToDictionary(j => j.Code);
        var todayCells = (await _db.MonthlyCells
                .Find(c => c.UserId == userId && c.Date == today && (c.Status == "PLANNED" || c.Status == "DONE"))
                .ToListAsync())
            .Where(c => jobs.ContainsKey(c.JobCode))
            .OrderBy(c => ShiftTimeHelper.GetStart(c.Date, c.DisplayText, out _))
            .ThenBy(c => c.Session).ThenBy(c => c.SlotIndex)
            .ToList();
        int sent = 0;

        // 1) Lịch dạy hôm nay — từ 5h sáng
        if (settings.Morning && todayCells.Count > 0 && now.Hour >= MorningHour && now.Hour <= MorningLastHour
            && await MarkOnceAsync($"{userId}|morning|{today}"))
        {
            var weekAgo = now.AddDays(-7).ToString("yyyy-MM-dd");
            var f = Builders<MonthlyCell>.Filter;
            var overdue = await _db.MonthlyCells.CountDocumentsAsync(
                f.Eq(c => c.UserId, userId) & f.Eq(c => c.Status, "PLANNED") & f.Lt(c => c.Date, today) & f.Gte(c => c.Date, weekAgo));
            var (title, body) = BuildMorning(now, todayCells, jobs, overdue);
            sent += await SendToUserAsync(userId, title, body, "morning-" + today, "./?tab=monthly&date=" + today);
        }

        // 2) Trước mỗi ca chưa dạy
        if (settings.BeforeShift)
        {
            foreach (var c in todayCells.Where(c => c.Status == "PLANNED"))
            {
                var start = ShiftTimeHelper.GetStart(c.Date, c.DisplayText, out var hasTime);
                if (!hasTime) continue;
                var minutesLeft = (start - now).TotalMinutes;
                if (minutesLeft <= 0 || minutesLeft > settings.BeforeMinutes) continue;
                if (!await MarkOnceAsync($"{userId}|before|{c.Id}|{start:yyyyMMddHHmm}")) continue;
                var (title, body) = BuildBefore(c, jobs, (int)Math.Round(minutesLeft));
                sent += await SendToUserAsync(userId, title, body, "before-" + c.Id, "./?tab=monthly&date=" + today);
            }
        }
        return sent;
    }

    // ---------- Nội dung ----------
    public static (string Title, string Body) BuildMorning(DateTime now, List<MonthlyCell> cells, Dictionary<string, Job> jobs, long overdue)
    {
        var title = $"☀️ {DayNames[(int)now.DayOfWeek]} {now:dd/MM} · {cells.Count} ca dạy hôm nay";
        var lines = cells.Select(c => "• " + ShiftLine(c, jobs[c.JobCode])).ToList();
        if (overdue > 0) lines.Add($"⚠️ Còn {overdue} ca mấy ngày trước chưa chấm công");
        return (title, string.Join("\n", lines));
    }

    public static (string Title, string Body) BuildBefore(MonthlyCell c, Dictionary<string, Job> jobs, int minutesLeft)
    {
        var job = jobs[c.JobCode];
        var left = minutesLeft >= 55 ? "1 tiếng nữa" : $"{minutesLeft} phút nữa";
        return ($"⏰ {left} dạy {job.Name}", ShiftLine(c, job, withJob: false));
    }

    private static string ShiftLine(MonthlyCell c, Job job, bool withJob = true)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(c.DisplayText)) parts.Add(c.DisplayText.Trim());
        if (withJob) parts.Add(job.Name);
        if (!string.IsNullOrWhiteSpace(c.Venue)) parts.Add("📍 " + c.Venue.Trim());
        return string.Join(" · ", parts);
    }
}
