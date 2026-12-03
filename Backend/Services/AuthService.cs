using CoachTracker.Auth;
using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;
using CoachTracker.Models;
using CoachTracker.Repositories.Interfaces;
using CoachTracker.Services.Interfaces;

namespace CoachTracker.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly TokenService _tokens;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IUserRepository users, TokenService tokens, ICurrentUser currentUser, ILogger<AuthService> logger)
    {
        _users = users;
        _tokens = tokens;
        _currentUser = currentUser;
        _logger = logger;
    }

    private static string NormalizeUsername(string username) => (username ?? "").Trim().ToLowerInvariant();

    private static UserDto ToDto(User u) => new()
    {
        Id = u.Id!,
        Username = u.Username,
        DisplayName = string.IsNullOrWhiteSpace(u.DisplayName) ? u.Username : u.DisplayName
    };

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var username = NormalizeUsername(request.Username);
        if (await _users.GetByUsernameAsync(username) != null)
            throw new ArgumentException("Tên đăng nhập này đã có người dùng, hãy chọn tên khác.");

        var isFirstUser = await _users.CountAsync() == 0;

        var user = new User
        {
            Username = username,
            DisplayName = (request.DisplayName ?? "").Trim(),
            PasswordHash = PasswordHasher.Hash(request.Password)
        };
        await _users.CreateAsync(user);

        // Tài khoản đầu tiên nhận lại toàn bộ dữ liệu đã nhập trước khi có đăng nhập
        long claimed = 0;
        if (isFirstUser)
        {
            claimed = await _users.ClaimOrphanDataAsync(user.Id!);
            if (claimed > 0)
                _logger.LogInformation("Đã gán {Count} bản ghi cũ cho tài khoản {User}", claimed, username);
        }

        var (token, expires) = _tokens.Create(user, request.RememberMe);
        return new AuthResponse { Token = token, ExpiresAt = expires, User = ToDto(user), ClaimedRecords = claimed };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _users.GetByUsernameAsync(NormalizeUsername(request.Username));
        if (user == null || !PasswordHasher.Verify(request.Password ?? "", user.PasswordHash))
            throw new UnauthorizedAccessException("Sai tên đăng nhập hoặc mật khẩu.");

        var (token, expires) = _tokens.Create(user, request.RememberMe);
        return new AuthResponse { Token = token, ExpiresAt = expires, User = ToDto(user) };
    }

    public async Task<UserDto> GetMeAsync()
    {
        var user = await _users.GetByIdAsync(_currentUser.Id)
                   ?? throw new UnauthorizedAccessException("Tài khoản không còn tồn tại, hãy đăng nhập lại.");
        return ToDto(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request)
    {
        var user = await _users.GetByIdAsync(_currentUser.Id)
                   ?? throw new UnauthorizedAccessException("Tài khoản không còn tồn tại, hãy đăng nhập lại.");
        if (!PasswordHasher.Verify(request.CurrentPassword ?? "", user.PasswordHash))
            throw new ArgumentException("Mật khẩu hiện tại không đúng.");
        await _users.UpdatePasswordAsync(user.Id!, PasswordHasher.Hash(request.NewPassword));
    }

    public async Task<UserDto> UpdateProfileAsync(UpdateProfileRequest request)
    {
        var user = await _users.GetByIdAsync(_currentUser.Id)
                   ?? throw new UnauthorizedAccessException("Tài khoản không còn tồn tại, hãy đăng nhập lại.");
        user.DisplayName = request.DisplayName.Trim();
        await _users.UpdateDisplayNameAsync(user.Id!, user.DisplayName);
        return ToDto(user);
    }
}
