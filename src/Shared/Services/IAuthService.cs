using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Shared.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RefreshTokenAsync(string refreshToken);
    Task<bool> RevokeTokenAsync(string refreshToken);
    Task<UserDto> GetUserProfileAsync(int userId);
    Task<UserDto> UpdateProfileAsync(int userId, UpdateProfileRequest request);
    Task<bool> ChangePasswordAsync(int userId, ChangePasswordRequest request);
    Task<bool> ValidateUserAsync(int userId);
    Task CleanupExpiredTokensAsync(CancellationToken cancellationToken = default);
    Task<bool> RevokeAllUserTokensAsync(int userId, CancellationToken cancellationToken = default);
}