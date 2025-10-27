using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OKX.Cosmos.Api.Services;
using OKX.Cosmos.Shared.Configuration;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;
using Xunit;

namespace OKX.Cosmos.Tests.Unit;

public class AuthServiceTests : IDisposable
{
    private readonly CosmosDbContext _context;
    private readonly Mock<IJwtService> _jwtServiceMock;
    private readonly Mock<IPasswordHashingService> _passwordHashingServiceMock;
    private readonly Mock<ILogger<AuthService>> _loggerMock;
    private readonly Mock<IOptions<JwtSettings>> _jwtSettingsMock;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        var options = new DbContextOptionsBuilder<CosmosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new CosmosDbContext(options);
        _jwtServiceMock = new Mock<IJwtService>();
        _passwordHashingServiceMock = new Mock<IPasswordHashingService>();
        _loggerMock = new Mock<ILogger<AuthService>>();
        _jwtSettingsMock = new Mock<IOptions<JwtSettings>>();

        var jwtSettings = new JwtSettings
        {
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        };
        _jwtSettingsMock.Setup(x => x.Value).Returns(jwtSettings);

        _authService = new AuthService(
            _context,
            _jwtServiceMock.Object,
            _passwordHashingServiceMock.Object,
            _loggerMock.Object,
            _jwtSettingsMock.Object
        );
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_ShouldCreateUser()
    {
        // Arrange
        var registerDto = new RegisterRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "TestPassword123!",
            FirstName = "Test",
            LastName = "User"
        };

        _passwordHashingServiceMock
            .Setup(x => x.HashPassword(registerDto.Password))
            .Returns("hashedpassword");

        _jwtServiceMock
            .Setup(x => x.GenerateAccessToken(It.IsAny<User>()))
            .Returns("access_token");

        _jwtServiceMock
            .Setup(x => x.GenerateRefreshToken())
            .Returns("refresh_token");

        // Act
        var result = await _authService.RegisterAsync(registerDto);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("access_token");
        result.RefreshToken.Should().Be("refresh_token");
        result.User.Should().NotBeNull();
        result.User.Username.Should().Be("testuser");
        result.User.Email.Should().Be("test@example.com");

        var userInDb = await _context.Users.FirstOrDefaultAsync(u => u.Email == "test@example.com");
        userInDb.Should().NotBeNull();
        userInDb!.PasswordHash.Should().Be("hashedpassword");
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_ShouldThrowException()
    {
        // Arrange
        var existingUser = new User
        {
            UserId = 1,
            Username = "existing",
            Email = "test@example.com",
            PasswordHash = "hash",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(existingUser);
        await _context.SaveChangesAsync();

        var registerDto = new RegisterRequest
        {
            Username = "newuser",
            Email = "test@example.com",
            Password = "TestPassword123!",
            FirstName = "New",
            LastName = "User"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _authService.RegisterAsync(registerDto));
        
        exception.Message.Should().Contain("already exists");
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnAuthResponse()
    {
        // Arrange
        var user = new User
        {
            UserId = 6,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var loginDto = new LoginRequest
        {
            UsernameOrEmail = "test@example.com",
            Password = "TestPassword123!"
        };

        _passwordHashingServiceMock
            .Setup(x => x.VerifyPassword("TestPassword123!", "hashedpassword"))
            .Returns(true);

        _jwtServiceMock
            .Setup(x => x.GenerateAccessToken(user))
            .Returns("access_token");

        _jwtServiceMock
            .Setup(x => x.GenerateRefreshToken())
            .Returns("refresh_token");

        // Act
        var result = await _authService.LoginAsync(loginDto);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("access_token");
        result.RefreshToken.Should().Be("refresh_token");
        result.User.Email.Should().Be("test@example.com");

        user.LastLoginAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task LoginAsync_WithInvalidCredentials_ShouldThrowException()
    {
        // Arrange
        var user = new User
        {
            UserId = 2,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "test@example.com",
            Password = "WrongPassword"
        };

        _passwordHashingServiceMock
            .Setup(x => x.VerifyPassword("WrongPassword", "hashedpassword"))
            .Returns(false);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(loginRequest));
        
        exception.Message.Should().Contain("Invalid credentials");
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ShouldThrowException()
    {
        // Arrange
        var user = new User
        {
            UserId = 7,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = false, // Inactive user
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "test@example.com",
            Password = "TestPassword123!"
        };

        // Setup password verification to return true so we can test the inactive user check
        _passwordHashingServiceMock
            .Setup(x => x.VerifyPassword("TestPassword123!", "hashedpassword"))
            .Returns(true);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.LoginAsync(loginRequest));
        
        exception.Message.Should().Contain("Account is disabled");
    }

    [Fact]
    public async Task RefreshTokenAsync_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var refreshToken = new RefreshToken
        {
            RefreshTokenId = 1,
            UserId = user.UserId,
            Token = "valid_refresh_token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            IsRevoked = false
        };

        _context.Users.Add(user);
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = "valid_refresh_token"
        };

        _jwtServiceMock
            .Setup(x => x.GenerateAccessToken(user))
            .Returns("new_access_token");

        _jwtServiceMock
            .Setup(x => x.GenerateRefreshToken())
            .Returns("new_refresh_token");

        // Act
        var result = await _authService.RefreshTokenAsync(refreshRequest.RefreshToken);

        // Assert
        result.Should().NotBeNull();
        result.AccessToken.Should().Be("new_access_token");
        result.RefreshToken.Should().Be("new_refresh_token");

        // Verify old token is revoked
        var oldToken = await _context.RefreshTokens.FindAsync(refreshToken.RefreshTokenId);
        oldToken!.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task RefreshTokenAsync_WithExpiredToken_ShouldThrowException()
    {
        // Arrange
        var user = new User
        {
            UserId = 2,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var refreshToken = new RefreshToken
        {
            RefreshTokenId = 2,
            UserId = user.UserId,
            Token = "expired_refresh_token",
            ExpiresAt = DateTime.UtcNow.AddDays(-1), // Expired
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            IsRevoked = false
        };

        _context.Users.Add(user);
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();

        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = "expired_refresh_token"
        };

        // Act & Assert
        var exception = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _authService.RefreshTokenAsync(refreshRequest.RefreshToken));
        
        exception.Message.Should().Contain("Invalid refresh token");
    }

    [Fact]
    public async Task ChangePasswordAsync_WithValidData_ShouldUpdatePassword()
    {
        // Arrange
        var userId = 5;
        var user = new User
        {
            UserId = userId,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "old_hashed_password",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var changePasswordRequest = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!"
        };

        _passwordHashingServiceMock
            .Setup(x => x.VerifyPassword("OldPassword123!", "old_hashed_password"))
            .Returns(true);

        _passwordHashingServiceMock
            .Setup(x => x.HashPassword("NewPassword123!"))
            .Returns("new_hashed_password");

        // Act
        await _authService.ChangePasswordAsync(userId, changePasswordRequest);

        // Assert
        var updatedUser = await _context.Users.FindAsync(userId);
        updatedUser!.PasswordHash.Should().Be("new_hashed_password");
        updatedUser.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task CleanupExpiredTokensAsync_ShouldRemoveExpiredTokens()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashedpassword",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var expiredToken = new RefreshToken
        {
            RefreshTokenId = 3,
            UserId = user.UserId,
            Token = "expired_token",
            ExpiresAt = DateTime.UtcNow.AddDays(-1),
            CreatedAt = DateTime.UtcNow.AddDays(-8),
            IsRevoked = false
        };

        var validToken = new RefreshToken
        {
            RefreshTokenId = 4,
            UserId = user.UserId,
            Token = "valid_token",
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            IsRevoked = false
        };

        _context.Users.Add(user);
        _context.RefreshTokens.AddRange(expiredToken, validToken);
        await _context.SaveChangesAsync();

        // Act
        await _authService.CleanupExpiredTokensAsync();

        // Assert
        var remainingTokens = await _context.RefreshTokens.ToListAsync();
        remainingTokens.Should().HaveCount(1);
        remainingTokens.First().Token.Should().Be("valid_token");
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}