using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class SyncWeeklyToMonthlyRequest
{
    [Required, RegularExpression(@"^\d{4}-\d{2}$", ErrorMessage = "MonthKey phải có dạng yyyy-MM")]
    public string MonthKey { get; set; } = string.Empty;
    public bool OverwriteExisting { get; set; } = false;

    /// <summary>
    /// EMPTY_ONLY  = chỉ điền ô trống
    /// UPDATE_INFO = điền ô trống + cập nhật giờ/sân/ghi chú cho ô đã có cùng Job (giữ trạng thái chấm công)
    /// OVERWRITE   = ghi đè các ô trùng vị trí (trạng thái về Dự kiến)
    /// Bỏ trống = dùng OverwriteExisting như cũ.
    /// </summary>
    /// SYNC        = đồng bộ: mọi ca CHƯA DẠY khớp theo lịch tuần (thêm / sửa / đổi Job / bỏ ca không còn),
    ///               giữ nguyên ca đã dạy, OFF, đổi cho thầy khác
    [RegularExpression("^(|SYNC|EMPTY_ONLY|UPDATE_INFO|OVERWRITE)$", ErrorMessage = "Mode phải là SYNC, EMPTY_ONLY, UPDATE_INFO hoặc OVERWRITE")]
    public string? Mode { get; set; }

    /// <summary>Chỉ dùng với SYNC: bỏ cả các ca chưa dạy tô tay / tạo trước đây không còn trong lịch tuần.</summary>
    public bool RemoveAllStalePlanned { get; set; }
}
