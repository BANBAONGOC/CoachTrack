using CoachTracker.DTOs.Requests;
using CoachTracker.DTOs.Responses;

namespace CoachTracker.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<UserDto> GetMeAsync();
    Task ChangePasswordAsync(ChangePasswordRequest request);
    Task<UserDto> UpdateProfileAsync(UpdateProfileRequest request);
}
