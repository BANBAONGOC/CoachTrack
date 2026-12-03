using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

public class WeeklySlot
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public int DayOfWeekIndex { get; set; }                  // 2=T2, 3=T3, 4=T4, 5=T5, 6=T6, 7=T7, 8=CN
    public string Session { get; set; } = "SANG";            // "SANG" hoặc "CHIEU"
    public int SlotIndex { get; set; }                       // Thứ tự dòng (0, 1, 2...)
    public string JobCode { get; set; } = string.Empty;
    public string DisplayText { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
}
