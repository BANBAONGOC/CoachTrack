namespace CoachTracker.DTOs.Responses;

/// <summary>1 khoản tiền của tháng trước chưa nhận đủ.</summary>
public class OutstandingItemDto
{
    public string MonthKey { get; set; } = string.Empty;
    public string JobCode { get; set; } = string.Empty;
    public string JobName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#3b78e7";
    // OPEN = đã dạy nhưng chưa chốt công | PENDING = chờ thanh toán | PARTIAL = đã nhận một phần
    public string Stage { get; set; } = "PENDING";
    public string? ClosingId { get; set; }
    public int DoneCount { get; set; }
    public decimal Amount { get; set; }             // Số tiền chốt (hoặc tạm tính nếu chưa chốt)
    public decimal PaidAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
}

public class OutstandingResponse
{
    public string CurrentMonthKey { get; set; } = string.Empty;
    public decimal TotalOutstanding { get; set; }
    public List<OutstandingItemDto> Items { get; set; } = new();
}
