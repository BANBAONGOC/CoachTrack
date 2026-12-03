using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class UpsertMonthlyCellRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Date phải có dạng yyyy-MM-dd")]
    public string Date { get; set; } = string.Empty;
    [Required, RegularExpression("^(SANG|CHIEU)$", ErrorMessage = "Session phải là SANG hoặc CHIEU")]
    public string Session { get; set; } = "SANG";
    [Range(0, 50)]
    public int SlotIndex { get; set; }
    public string? JobCode { get; set; }
    public string DisplayText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    [RegularExpression("^(PLANNED|DONE|OFF|SWAPPED)$", ErrorMessage = "Status phải là PLANNED, DONE, OFF hoặc SWAPPED")]
    public string Status { get; set; } = "PLANNED";
    [Range(0, 100_000_000)]
    public decimal? Price { get; set; }
    [StringLength(100)]
    public string? SubstituteName { get; set; }
}
