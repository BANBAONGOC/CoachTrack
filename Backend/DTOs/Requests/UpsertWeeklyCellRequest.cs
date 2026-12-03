using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class UpsertWeeklyCellRequest
{
    [Range(2, 8, ErrorMessage = "DayOfWeekIndex từ 2 (T2) đến 8 (CN)")]
    public int DayOfWeekIndex { get; set; }
    [Required, RegularExpression("^(SANG|CHIEU)$", ErrorMessage = "Session phải là SANG hoặc CHIEU")]
    public string Session { get; set; } = "SANG";
    [Range(0, 50)]
    public int SlotIndex { get; set; }
    public string? JobCode { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}
