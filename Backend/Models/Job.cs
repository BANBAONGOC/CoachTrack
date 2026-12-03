using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CoachTracker.Models;

public class Job
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    // Chủ sở hữu dữ liệu (tài khoản đăng nhập). Không trả ra / không nhận từ Frontend.
    [System.Text.Json.Serialization.JsonIgnore]
    public string UserId { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;
    [Required(ErrorMessage = "Tên Job không được để trống"), StringLength(100)]
    public string Name { get; set; } = string.Empty;
    [RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string ColorHex { get; set; } = "#3b78e7";
    [RegularExpression("^#[0-9a-fA-F]{6}$")]
    public string TextColorHex { get; set; } = "#ffffff";
    public string DefaultTimeText { get; set; } = string.Empty;
    public string DefaultVenue { get; set; } = "";
    [Range(0, 100_000_000)]
    public decimal DefaultPrice { get; set; }
    public int SortOrder { get; set; } = 0;

    // Hình thức nhận tiền: "POSTPAID" = trả sau (theo buổi đã dạy), "PREPAID" = trả trước theo gói buổi
    [RegularExpression("^(POSTPAID|PREPAID)$", ErrorMessage = "PaymentType phải là POSTPAID hoặc PREPAID")]
    public string PaymentType { get; set; } = "POSTPAID";
}
