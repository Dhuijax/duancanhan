using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Controllers;

/// <summary>
/// Authentication controller for user registration, login, and token management
/// </summary>
[Route("api/[controller]")]
public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Register a new user account
    /// </summary>
    /// <param name="request">User registration data</param>
    /// <returns>Authentication response with access token and user information</returns>
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Register([FromBody] RegisterRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<AuthResponse>();
        }

        return await ExecuteAsync(async () =>
        {
            var response = await _authService.RegisterAsync(request);
            _logger.LogInformation("User {Username} registered successfully", request.Username);
            return response;
        }, "Registration failed");
    }

    /// <summary>
    /// Authenticate user and generate access token
    /// </summary>
    /// <param name="request">User login credentials</param>
    /// <returns>Authentication response with access token and user information</returns>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<AuthResponse>();
        }

        return await ExecuteAsync(async () =>
        {
            var response = await _authService.LoginAsync(request);
            _logger.LogInformation("User {UsernameOrEmail} logged in successfully", request.UsernameOrEmail);
            return response;
        }, "Login failed");
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    /// <param name="request">Refresh token request</param>
    /// <returns>New authentication response with refreshed tokens</returns>
    [HttpPost("refresh")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<AuthResponse>();
        }

        return await ExecuteAsync(async () =>
        {
            var response = await _authService.RefreshTokenAsync(request.RefreshToken);
            _logger.LogInformation("Token refreshed successfully");
            return response;
        }, "Token refresh failed");
    }

    /// <summary>
    /// Logout user and invalidate refresh token
    /// </summary>
    /// <returns>Success response</returns>
    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<string>>> Logout()
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (userId.HasValue)
            {
                await _authService.RevokeAllUserTokensAsync(userId.Value);
                _logger.LogInformation("User {UserId} logged out successfully", userId);
            }
            return "Logged out successfully";
        }, "Logout failed");
    }

    /// <summary>
    /// Get current user profile information
    /// </summary>
    /// <returns>User profile data</returns>
    [HttpGet("profile")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetProfile()
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var user = await _authService.GetUserProfileAsync(userId.Value);
            _logger.LogInformation("Profile retrieved for user {UserId}", userId);
            return user;
        }, "Failed to retrieve profile");
    }

    /// <summary>
    /// Update current user profile information
    /// </summary>
    /// <param name="request">Updated profile data</param>
    /// <returns>Updated user profile</returns>
    [HttpPut("profile")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<UserDto>();
        }

        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var user = await _authService.UpdateProfileAsync(userId.Value, request);
            _logger.LogInformation("Profile updated for user {UserId}", userId);
            return user;
        }, "Failed to update profile");
    }

    /// <summary>
    /// Change user password
    /// </summary>
    /// <param name="request">Password change request with current and new password</param>
    /// <returns>Success response</returns>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<string>>> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<string>();
        }

        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            await _authService.ChangePasswordAsync(userId.Value, request);
            _logger.LogInformation("Password changed for user {UserId}", userId);
            return "Password changed successfully";
        }, "Failed to change password");
    }

    /// <summary>
    /// Validate access token
    /// </summary>
    /// <returns>Token validation result</returns>
    [HttpGet("validate")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<object>>> ValidateToken()
    {
        return await ExecuteAsync(() =>
        {
            var userId = GetCurrentUserId();
            var username = GetCurrentUsername();
            
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("Invalid user ID in token");
            }
            
            _logger.LogInformation("Token validated for user {UserId}", userId);
            
            var payload = (object)new { 
                valid = true, 
                userId = userId.Value,
                username = username
            };
            return Task.FromResult(payload);
        }, "Token validation failed");
    }


}