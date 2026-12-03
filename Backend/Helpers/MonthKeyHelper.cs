using System.Globalization;

namespace CoachTracker.Helpers;

public static class MonthKeyHelper
{
    /// <summary>Trả về monthKey hợp lệ dạng yyyy-MM; rỗng => tháng hiện tại.</summary>
    public static string Normalize(string? monthKey)
    {
        if (string.IsNullOrWhiteSpace(monthKey))
            return DateTime.Now.ToString("yyyy-MM");

        if (!DateTime.TryParseExact(monthKey, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            throw new ArgumentException($"monthKey '{monthKey}' không hợp lệ, phải có dạng yyyy-MM");

        return monthKey;
    }

    /// <summary>
    /// Tuần thứ mấy trong tháng, tính theo tuần lịch Chủ nhật → Thứ bảy
    /// (Tuần 1 = từ ngày 1 đến Thứ bảy đầu tiên).
    /// </summary>
    public static int WeekOfMonth(DateTime date)
    {
        var firstDow = (int)new DateTime(date.Year, date.Month, 1).DayOfWeek; // CN = 0
        return (date.Day - 1 + firstDow) / 7 + 1;
    }

    public static (int Year, int Month) Parse(string monthKey)
    {
        var normalized = Normalize(monthKey);
        var dt = DateTime.ParseExact(normalized, "yyyy-MM", CultureInfo.InvariantCulture);
        return (dt.Year, dt.Month);
    }
}
