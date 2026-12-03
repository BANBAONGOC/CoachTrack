using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class ToggleStatusRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Date phải có dạng yyyy-MM-dd")]
    public string Date { get; set; } = string.Empty;
    [Required, RegularExpression("^(SANG|CHIEU)$", ErrorMessage = "Session phải là SANG hoặc CHIEU")]
    public string Session { get; set; } = "SANG";
    [Range(0, 50)]
    public int SlotIndex { get; set; }
    [RegularExpression("^(PLANNED|DONE|OFF|SWAPPED)$", ErrorMessage = "Status phải là PLANNED, DONE, OFF hoặc SWAPPED")]
    public string? TargetStatus { get; set; }
}
