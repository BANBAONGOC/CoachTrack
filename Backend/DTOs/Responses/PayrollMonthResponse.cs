using CoachTracker.Models;

namespace CoachTracker.DTOs.Responses;

public class PayrollRowDto
{
    public string JobCode { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#3b78e7";
    public string PaymentType { get; set; } = "POSTPAID";
    public decimal DefaultPrice { get; set; }

    // Trong tháng
    public int DoneCount { get; set; }
    public int PlannedCount { get; set; }
    public decimal DoneValue { get; set; }          // Tổng tiền các ca đã dạy trong tháng
    public decimal ReceivedThisMonth { get; set; }  // Tiền đã nhận ghi cho tháng này

    // Trả sau
    public decimal Expected { get; set; }           // Phải nhận = DoneValue (trả sau)
    public decimal Remaining { get; set; }          // Expected - Received (âm = nhận dư)

    // Trả trước theo gói (tính dồn tới hết tháng)
    public int PackageSessions { get; set; }        // Tổng số buổi các gói đã mua
    public int UsedSessions { get; set; }           // Tổng số buổi đã dạy
    public int SessionsLeft { get; set; }           // Còn lại (âm = dạy vượt gói)
    public decimal Shortfall { get; set; }          // Tiền cần thu thêm khi dạy vượt gói

    // NONE | UNPAID | PARTIAL | PAID | OVERPAID | PREPAID_OK | PREPAID_SHORT
    public string Status { get; set; } = "NONE";

    // ---- Chốt công từng Job ----
    // OPEN = chưa chốt | PENDING = chờ thanh toán | PARTIAL = đã nhận một phần | PAID = đã thanh toán
    public string Stage { get; set; } = "OPEN";
    public decimal SuggestedAmount { get; set; }    // Số tiền gợi ý khi chốt (chưa chốt)
    public string? ClosingId { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int ClosedDoneCount { get; set; }
    public decimal ClosedCalculatedAmount { get; set; }
    public decimal ClosedAmount { get; set; }
    public string ClosingNote { get; set; } = string.Empty;
    public decimal PaidAmount { get; set; }         // Đã nhận cho phần chốt (không tính tiền mua gói)
    public decimal OutstandingAmount { get; set; }  // Còn lại = ClosedAmount - PaidAmount
    public string? PaidAt { get; set; }             // Ngày nhận đủ (yyyy-MM-dd)
}

public class PayrollMonthResponse
{
    public string MonthKey { get; set; } = string.Empty;
    public bool IsClosed { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal TotalExpected { get; set; }      // Phải nhận (trả sau) + tiền thiếu gói
    public decimal TotalReceived { get; set; }      // Đã nhận trong tháng (mọi Job)
    public decimal TotalOutstanding { get; set; }   // Còn chờ nhận

    public decimal TotalOpenAmount { get; set; }      // Tạm tính của các Job chưa chốt
    public decimal TotalPendingAmount { get; set; }   // Còn lại của các Job chờ thanh toán
    public decimal TotalPaidClosedAmount { get; set; } // Tổng các Job đã thanh toán xong
    public List<PayrollRowDto> Rows { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
}
