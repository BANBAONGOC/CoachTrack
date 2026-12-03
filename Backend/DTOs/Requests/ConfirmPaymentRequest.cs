using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

/// <summary>Xác nhận đã nhận tiền cho 1 Job đã chốt (nhận đủ hoặc một phần).</summary>
public class ConfirmPaymentRequest
{
    [Range(1, 1_000_000_000, ErrorMessage = "Số tiền nhận phải lớn hơn 0")]
    public decimal Amount { get; set; }

    [Required, RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "Ngày nhận phải có dạng yyyy-MM-dd")]
    public string Date { get; set; } = string.Empty;

    [RegularExpression("^(CASH|TRANSFER)$", ErrorMessage = "Method phải là CASH hoặc TRANSFER")]
    public string Method { get; set; } = "TRANSFER";

    [StringLength(200)]
    public string? Note { get; set; }
}
