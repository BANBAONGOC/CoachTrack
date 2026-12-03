using System.ComponentModel.DataAnnotations;

namespace CoachTracker.DTOs.Requests;

public class RegisterRequest
{
    [Required(ErrorMessage = "Nhập tên đăng nhập")]
    [RegularExpression("^[a-zA-Z0-9._]{3,30}$",
        ErrorMessage = "Tên đăng nhập 3–30 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nhập mật khẩu")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string Password { get; set; } = string.Empty;

    [StringLength(60, ErrorMessage = "Tên hiển thị tối đa 60 ký tự")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Ghi nhớ đăng nhập 3 tháng</summary>
    public bool RememberMe { get; set; } = true;
}

public class LoginRequest
{
    [Required(ErrorMessage = "Nhập tên đăng nhập")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nhập mật khẩu")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Ghi nhớ đăng nhập 3 tháng (không tick: hết hạn sau 1 ngày / khi đóng trình duyệt)</summary>
    public bool RememberMe { get; set; }
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Nhập mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nhập mật khẩu mới")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
    public string NewPassword { get; set; } = string.Empty;
}

public class UpdateProfileRequest
{
    [Required(ErrorMessage = "Nhập tên hiển thị")]
    [StringLength(60, ErrorMessage = "Tên hiển thị tối đa 60 ký tự")]
    public string DisplayName { get; set; } = string.Empty;
}
