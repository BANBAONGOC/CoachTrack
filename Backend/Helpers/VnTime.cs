namespace CoachTracker.Helpers;

/// <summary>
/// Giờ Việt Nam (UTC+7). Server như Render chạy giờ UTC nên KHÔNG dùng DateTime.Now
/// để so với giờ dạy / tháng hiện tại, mà dùng VnTime.Now.
/// </summary>
public static class VnTime
{
    private static readonly TimeZoneInfo? Zone = FindZone();

    private static TimeZoneInfo? FindZone()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { /* thử id tiếp theo */ }
        }
        return null;
    }

    public static DateTime Now => FromUtc(DateTime.UtcNow);

    public static DateTime FromUtc(DateTime utc)
    {
        if (utc.Kind == DateTimeKind.Local) utc = utc.ToUniversalTime();
        var u = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return Zone != null ? TimeZoneInfo.ConvertTimeFromUtc(u, Zone) : u.AddHours(7);
    }
}
