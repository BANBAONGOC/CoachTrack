using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

public class MonthlyCell
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public string MonthKey { get; set; } = string.Empty;     // VD: "2026-12"
    public string Date { get; set; } = string.Empty;         // VD: "2026-12-05"
    public string Session { get; set; } = "SANG";            // "SANG" hoặc "CHIEU"
    public int SlotIndex { get; set; }
    public string JobCode { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public string Status { get; set; } = "PLANNED";          // "PLANNED" | "DONE" | "OFF" | "SWAPPED"
    public decimal Price { get; set; }

    // Khi Status = "SWAPPED": tên thầy/cô dạy thay ca này (ca không tính vào lương của mình)
    public string SubstituteName { get; set; } = string.Empty;

    // true = ô do "Đổ lịch từ tuần" tạo ra; false = tô / sửa tay (null = dữ liệu cũ, không rõ nguồn)
    public bool? FromWeekly { get; set; }
}
