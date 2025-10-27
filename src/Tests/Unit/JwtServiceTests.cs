using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OKX.Cosmos.Api.Services;
using OKX.Cosmos.Shared.Configuration;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace OKX.Cosmos.Tests.Unit;

public class JwtServiceTests
{
    private readonly JwtService _jwtService;
    private readonly JwtSettings _jwtSettings;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<ILogger<JwtService>> _loggerMock;

    public JwtServiceTests()
    {
        _jwtSettings = new JwtSettings
        {
            SecretKey = "ThisIsAVeryLongSecretKeyForTestingPurposesOnly123456789",
            Issuer = "OKX.Cosmos.Test",
            Audience = "OKX.Cosmos.Test.Client",
            AccessTokenExpirationMinutes = 15,
            RefreshTokenExpirationDays = 7
        };

        _configurationMock = new Mock<IConfiguration>();
        _loggerMock = new Mock<ILogger<JwtService>>();

        // Setup configuration mock
        var jwtSectionMock = new Mock<IConfigurationSection>();
        jwtSectionMock.Setup(x => x["SecretKey"]).Returns(_jwtSettings.SecretKey);
        jwtSectionMock.Setup(x => x["Issuer"]).Returns(_jwtSettings.Issuer);
        jwtSectionMock.Setup(x => x["Audience"]).Returns(_jwtSettings.Audience);
        jwtSectionMock.Setup(x => x["AccessTokenExpirationMinutes"]).Returns(_jwtSettings.AccessTokenExpirationMinutes.ToString());
        
        _configurationMock.Setup(x => x.GetSection("JwtSettings")).Returns(jwtSectionMock.Object);

        _jwtService = new JwtService(_configurationMock.Object, _loggerMock.Object);
    }

    [Fact]
    public void GenerateAccessToken_WithValidUser_ShouldReturnValidToken()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User"
        };

        // Act
        var token = _jwtService.GenerateAccessToken(user);

        // Assert
        token.Should().NotBeNullOrEmpty();

        // Verify token structure
        var tokenHandler = new JwtSecurityTokenHandler();
        var jsonToken = tokenHandler.ReadJwtToken(token);

        jsonToken.Should().NotBeNull();
        jsonToken.Issuer.Should().Be(_jwtSettings.Issuer);
        jsonToken.Audiences.Should().Contain(_jwtSettings.Audience);

        // Verify claims
        var claims = jsonToken.Claims.ToList();
        claims.Should().Contain(c => c.Type == ClaimTypes.NameIdentifier && c.Value == user.UserId.ToString());
        claims.Should().Contain(c => c.Type == ClaimTypes.Name && c.Value == user.Username);
        claims.Should().Contain(c => c.Type == ClaimTypes.Email && c.Value == user.Email);
        claims.Should().Contain(c => c.Type == "userId" && c.Value == user.UserId.ToString());
        claims.Should().Contain(c => c.Type == "username" && c.Value == user.Username);
        claims.Should().Contain(c => c.Type == "email" && c.Value == user.Email);

        // Verify expiration
        var expirationTime = jsonToken.ValidTo;
        var expectedExpiration = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);
        expirationTime.Should().BeCloseTo(expectedExpiration, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnUniqueTokens()
    {
        // Act
        var token1 = _jwtService.GenerateRefreshToken();
        var token2 = _jwtService.GenerateRefreshToken();

        // Assert
        token1.Should().NotBeNullOrEmpty();
        token2.Should().NotBeNullOrEmpty();
        token1.Should().NotBe(token2);

        // Verify token length (base64 encoded 64 bytes should be 88 characters)
        token1.Length.Should().Be(88);
        token2.Length.Should().Be(88);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ShouldReturnTrue()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User"
        };

        var token = _jwtService.GenerateAccessToken(user);

        // Act
        var isValid = _jwtService.ValidateToken(token);

        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void ValidateToken_WithInvalidToken_ShouldReturnFalse()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var isValid = _jwtService.ValidateToken(invalidToken);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateToken_WithExpiredToken_ShouldReturnFalse()
    {
        // Arrange
        var expiredJwtSettings = new JwtSettings
        {
            SecretKey = "ThisIsAVeryLongSecretKeyForTestingPurposesOnly123456789",
            Issuer = "OKX.Cosmos.Test",
            Audience = "OKX.Cosmos.Test.Client",
            AccessTokenExpirationMinutes = -1, // Expired immediately
            RefreshTokenExpirationDays = 7
        };

        // Setup expired configuration mock
        var expiredConfigMock = new Mock<IConfiguration>();
        var expiredLoggerMock = new Mock<ILogger<JwtService>>();
        var expiredJwtSectionMock = new Mock<IConfigurationSection>();
        expiredJwtSectionMock.Setup(x => x["SecretKey"]).Returns(expiredJwtSettings.SecretKey);
        expiredJwtSectionMock.Setup(x => x["Issuer"]).Returns(expiredJwtSettings.Issuer);
        expiredJwtSectionMock.Setup(x => x["Audience"]).Returns(expiredJwtSettings.Audience);
        expiredJwtSectionMock.Setup(x => x["AccessTokenExpirationMinutes"]).Returns(expiredJwtSettings.AccessTokenExpirationMinutes.ToString());
        
        expiredConfigMock.Setup(x => x.GetSection("JwtSettings")).Returns(expiredJwtSectionMock.Object);

        var expiredJwtService = new JwtService(expiredConfigMock.Object, expiredLoggerMock.Object);

        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com"
        };

        var expiredToken = expiredJwtService.GenerateAccessToken(user);

        // Wait a moment to ensure token is expired
        Thread.Sleep(100);

        // Act
        var isValid = _jwtService.ValidateToken(expiredToken);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void ValidateToken_WithTamperedToken_ShouldReturnFalse()
    {
        // Arrange
        var user = new User
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com"
        };

        var validToken = _jwtService.GenerateAccessToken(user);
        
        // Tamper with the token by changing a character
        var tamperedToken = validToken.Substring(0, validToken.Length - 5) + "XXXXX";

        // Act
        var isValid = _jwtService.ValidateToken(tamperedToken);

        // Assert
        isValid.Should().BeFalse();
    }



    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("   ")]
    public void ValidateToken_WithNullOrEmptyToken_ShouldReturnFalse(string token)
    {
        // Act
        var isValid = _jwtService.ValidateToken(token);

        // Assert
        isValid.Should().BeFalse();
    }



    [Fact]
    public void GenerateAccessToken_WithUserWithoutOptionalFields_ShouldStillWork()
    {
        // Arrange
        var user = new User
        {
            UserId = 2,
            Username = "testuser",
            Email = "test@example.com"
            // FirstName and LastName are null
        };

        // Act
        var token = _jwtService.GenerateAccessToken(user);

        // Assert
        token.Should().NotBeNullOrEmpty();

        var tokenHandler = new JwtSecurityTokenHandler();
        var jsonToken = tokenHandler.ReadJwtToken(token);

        var claims = jsonToken.Claims.ToList();
        claims.Should().Contain(c => c.Type == ClaimTypes.NameIdentifier && c.Value == user.UserId.ToString());
        claims.Should().Contain(c => c.Type == ClaimTypes.Name && c.Value == user.Username);
        claims.Should().Contain(c => c.Type == ClaimTypes.Email && c.Value == user.Email);

        // FirstName and LastName claims should not be present when null
        claims.Should().NotContain(c => c.Type == ClaimTypes.GivenName);
        claims.Should().NotContain(c => c.Type == ClaimTypes.Surname);
    }
}