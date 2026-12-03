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

    public static bool CanMarkDone(string date, string? displayText, out string reason)
    {
        var end = GetEnd(date, displayText, out var hasTime);
        if (DateTime.Now >= end)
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
