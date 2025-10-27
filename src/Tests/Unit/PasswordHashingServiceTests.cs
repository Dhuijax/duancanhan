using FluentAssertions;
using OKX.Cosmos.Shared.Services;
using Xunit;

namespace OKX.Cosmos.Tests.Unit;

public class PasswordHashingServiceTests
{
    private readonly PasswordHashingService _passwordHashingService;

    public PasswordHashingServiceTests()
    {
        _passwordHashingService = new PasswordHashingService();
    }

    [Fact]
    public void HashPassword_WithValidPassword_ShouldReturnHashedPassword()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hashedPassword = _passwordHashingService.HashPassword(password);

        // Assert
        hashedPassword.Should().NotBeNullOrEmpty();
        hashedPassword.Should().NotBe(password);
        hashedPassword.Length.Should().Be(60); // BCrypt hash length
        hashedPassword.Should().StartWith("$2a$"); // BCrypt prefix
    }

    [Fact]
    public void HashPassword_WithSamePassword_ShouldReturnDifferentHashes()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hash1 = _passwordHashingService.HashPassword(password);
        var hash2 = _passwordHashingService.HashPassword(password);

        // Assert
        hash1.Should().NotBe(hash2); // BCrypt uses salt, so hashes should be different
        hash1.Length.Should().Be(60);
        hash2.Length.Should().Be(60);
    }

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
    {
        // Arrange
        var password = "TestPassword123!";
        var hashedPassword = _passwordHashingService.HashPassword(password);

        // Act
        var result = _passwordHashingService.VerifyPassword(password, hashedPassword);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var correctPassword = "TestPassword123!";
        var incorrectPassword = "WrongPassword123!";
        var hashedPassword = _passwordHashingService.HashPassword(correctPassword);

        // Act
        var result = _passwordHashingService.VerifyPassword(incorrectPassword, hashedPassword);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithEmptyPassword_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";
        var hashedPassword = _passwordHashingService.HashPassword(password);

        // Act
        var result = _passwordHashingService.VerifyPassword("", hashedPassword);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithNullPassword_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";
        var hashedPassword = _passwordHashingService.HashPassword(password);

        // Act
        var result = _passwordHashingService.VerifyPassword(null!, hashedPassword);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithInvalidHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";
        var invalidHash = "invalid_hash";

        // Act
        var result = _passwordHashingService.VerifyPassword(password, invalidHash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithEmptyHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var result = _passwordHashingService.VerifyPassword(password, "");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithNullHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var result = _passwordHashingService.VerifyPassword(password, null!);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("password")]
    [InlineData("Password123")]
    [InlineData("MyVeryLongPasswordWithSpecialCharacters!@#$%^&*()")]
    [InlineData("短密码")]
    [InlineData("пароль")]
    [InlineData("🔒🔑")]
    public void HashPassword_WithVariousPasswords_ShouldWorkCorrectly(string password)
    {
        // Act
        var hashedPassword = _passwordHashingService.HashPassword(password);
        var verificationResult = _passwordHashingService.VerifyPassword(password, hashedPassword);

        // Assert
        hashedPassword.Should().NotBeNullOrEmpty();
        hashedPassword.Should().NotBe(password);
        hashedPassword.Length.Should().Be(60);
        verificationResult.Should().BeTrue();
    }

    [Fact]
    public void HashPassword_WithVeryLongPassword_ShouldWorkCorrectly()
    {
        // Arrange
        var longPassword = new string('a', 1000); // 1000 character password

        // Act
        var hashedPassword = _passwordHashingService.HashPassword(longPassword);
        var verificationResult = _passwordHashingService.VerifyPassword(longPassword, hashedPassword);

        // Assert
        hashedPassword.Should().NotBeNullOrEmpty();
        hashedPassword.Length.Should().Be(60);
        verificationResult.Should().BeTrue();
    }

    [Fact]
    public void HashPassword_Performance_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var password = "TestPassword123!";
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var hashedPassword = _passwordHashingService.HashPassword(password);
        stopwatch.Stop();

        // Assert
        hashedPassword.Should().NotBeNullOrEmpty();
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1000); // Should complete within 1 second
    }

    [Fact]
    public void VerifyPassword_Performance_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var password = "TestPassword123!";
        var hashedPassword = _passwordHashingService.HashPassword(password);
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        // Act
        var result = _passwordHashingService.VerifyPassword(password, hashedPassword);
        stopwatch.Stop();

        // Assert
        result.Should().BeTrue();
        stopwatch.ElapsedMilliseconds.Should().BeLessThan(1000); // Should complete within 1 second
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void HashPassword_WithNullOrEmptyPassword_ShouldThrowException(string password)
    {
        // Act & Assert
        var action = () => _passwordHashingService.HashPassword(password);
        action.Should().Throw<ArgumentException>();
    }
}