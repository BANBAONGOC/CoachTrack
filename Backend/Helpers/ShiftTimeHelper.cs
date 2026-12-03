using System.Globalization;
using System.Text.RegularExpressions;

namespace CoachTracker.Helpers;

/// <summary>Tính thời điểm kết thúc ca để biết đã được chấm công "Đã dạy" hay chưa.</summary>
public static class ShiftTimeHelper
{
    private static readonly Regex RangeRegex =
        new(@"(\d{1,2})\s*[hH:]\s*(\d{0,2})\s*[-–]\s*(\d{1,2})\s*[hH:]?\s*(\d{0,2})", RegexOptions.Compiled);

    /// <summary>
    /// Thời điểm kết thúc ca. Có giờ (VD "17h10-18h10") => ngày + 18:10.
    /// Không đọc được giờ => đầu ngày (cho chấm từ đầu ngày hôm đó).
    /// </summary>
    public static DateTime GetEnd(string date, string? displayText, out bool hasTime)
    {
        hasTime = false;
        var day = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(displayText)) return day;

        var m = RangeRegex.Match(displayText);
        if (!m.Success) return day;

        int h = int.Parse(m.Groups[3].Value);
        int min = string.IsNullOrEmpty(m.Groups[4].Value) ? 0 : int.Parse(m.Groups[4].Value);
        if (h > 23 || min > 59) return day;

        hasTime = true;
        return day.AddHours(h).AddMinutes(min);
    }

    /// <summary>Giờ bắt đầu ca (VD "17h-18h30" => ngày + 17:00). Không có giờ => hasTime = false.</summary>
    public static DateTime GetStart(string date, string? displayText, out bool hasTime)
    {
        hasTime = false;
        var day = DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (string.IsNullOrWhiteSpace(displayText)) return day;
        var m = RangeRegex.Match(displayText);
        if (!m.Success) return day;
        int h = int.Parse(m.Groups[1].Value);
        int min = string.IsNullOrEmpty(m.Groups[2].Value) ? 0 : int.Parse(m.Groups[2].Value);
        if (h > 23 || min > 59) return day;
        hasTime = true;
        return day.AddHours(h).AddMinutes(min);
    }

    /// <summary>Số giờ của ca từ chữ "17h-18h30"; không đọc được giờ thì tính 1,5 giờ.</summary>
    public static double DurationHours(string? displayText)
    {
        if (string.IsNullOrWhiteSpace(displayText)) return 1.5;
        var m = RangeRegex.Match(displayText);
        if (!m.Success) return 1.5;
        int h1 = int.Parse(m.Groups[1].Value);
        int m1 = string.IsNullOrEmpty(m.Groups[2].Value) ? 0 : int.Parse(m.Groups[2].Value);
        int h2 = int.Parse(m.Groups[3].Value);
        int m2 = string.IsNullOrEmpty(m.Groups[4].Value) ? 0 : int.Parse(m.Groups[4].Value);
        double diff = ((h2 * 60 + m2) - (h1 * 60 + m1)) / 60.0;
        return diff > 0 && diff <= 12 ? diff : 1.5;
    }

    public static bool CanMarkDone(string date, string? displayText, out string reason)
    {
        var end = GetEnd(date, displayText, out var hasTime);
        if (VnTime.Now >= end)
        {
            reason = string.Empty;
            return true;
        }

        reason = hasTime
            ? $"Chưa thể chấm công: ca kết thúc lúc {end:HH\\hmm} ngày {end:dd/MM/yyyy}."
            : $"Chưa thể chấm công: chưa tới ngày {end:dd/MM/yyyy}.";
        return false;
    }
}
