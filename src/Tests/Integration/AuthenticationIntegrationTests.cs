using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Controllers;
using Xunit;

namespace OKX.Cosmos.Tests.Integration;

public class AuthenticationIntegrationTests : IClassFixture<TestApplicationFactory<Program>>
{
    private readonly TestApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public AuthenticationIntegrationTests(TestApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    [Fact]
    public async Task Register_WithValidData_ShouldReturnSuccessAndCreateUser()
    {
        // Arrange
        var registerRequest = new RegisterRequest
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "TestPassword123!",
            FirstName = "Test",
            LastName = "User"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(content, _jsonOptions);
        
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.User.Should().NotBeNull();
        apiResponse.Data.User.Username.Should().Be("testuser");
        apiResponse.Data.User.Email.Should().Be("test@example.com");
        
        // Verify user was created in database
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
        var user = await context.Users.FirstOrDefaultAsync(u => u.Username == "testuser");
        user.Should().NotBeNull();
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturnBadRequest()
    {
        // Arrange - First create a user
        var firstUser = new RegisterRequest
        {
            Username = "firstuser",
            Email = "duplicate@example.com",
            Password = "Password123!",
            FirstName = "First",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", firstUser);
        
        // Try to register with same email
        var duplicateUser = new RegisterRequest
        {
            Username = "seconduser",
            Email = "duplicate@example.com",
            Password = "Password123!",
            FirstName = "Second",
            LastName = "User"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", duplicateUser);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<ApiErrorResponse>(content, _jsonOptions);
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnSuccessAndToken()
    {
        // Arrange - First register a user
        var registerRequest = new RegisterRequest
        {
            Username = "loginuser",
            Email = "login@example.com",
            Password = "LoginPassword123!",
            FirstName = "Login",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "loginuser",
            Password = "LoginPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(content, _jsonOptions);
        
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.User.Should().NotBeNull();
        apiResponse.Data.User.Username.Should().Be("loginuser");
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        // Arrange
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "nonexistent@example.com",
            Password = "WrongPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        
        var content = await response.Content.ReadAsStringAsync();
        var errorResponse = JsonSerializer.Deserialize<ApiErrorResponse>(content, _jsonOptions);
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldReturnNewTokens()
    {
        // Arrange - First register and login to get tokens
        var registerRequest = new RegisterRequest
        {
            Username = "refreshuser",
            Email = "refresh@example.com",
            Password = "RefreshPassword123!",
            FirstName = "Refresh",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "refreshuser",
            Password = "RefreshPassword123!"
        };
        
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var loginResult = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(loginContent, _jsonOptions);
        
        var refreshRequest = new RefreshTokenRequest
        {
            RefreshToken = loginResult!.Data!.RefreshToken
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/refresh", refreshRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(content, _jsonOptions);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        apiResponse.Data.AccessToken.Should().NotBe(loginResult.Data.AccessToken);
    }

    [Fact]
    public async Task GetProfile_WithValidToken_ShouldReturnUserProfile()
    {
        // Arrange - First register and login to get token
        var registerRequest = new RegisterRequest
        {
            Username = "profileuser",
            Email = "profile@example.com",
            Password = "ProfilePassword123!",
            FirstName = "Profile",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "profileuser",
            Password = "ProfilePassword123!"
        };
        
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(loginContent, _jsonOptions);
        
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse!.Data!.AccessToken);

        // Act
        var response = await _client.GetAsync("/api/auth/profile");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<UserDto>>(content, _jsonOptions);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Email.Should().Be("profile@example.com");
        apiResponse.Data.Username.Should().Be("profileuser");
    }

    [Fact]
    public async Task GetProfile_WithoutToken_ShouldReturnUnauthorized()
    {
        // Ensure no authorization header is set
        _client.DefaultRequestHeaders.Authorization = null;
        
        // Act
        var response = await _client.GetAsync("/api/auth/profile");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateProfile_WithValidData_ShouldReturnUpdatedProfile()
    {
        // Arrange - First register and login to get token
        var registerRequest = new RegisterRequest
        {
            Username = "updateuser",
            Email = "update@example.com",
            Password = "UpdatePassword123!",
            FirstName = "Original",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "updateuser",
            Password = "UpdatePassword123!"
        };
        
        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(loginContent, _jsonOptions);
        
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse!.Data!.AccessToken);
        
        var updateRequest = new UpdateProfileRequest
        {
            FirstName = "Updated",
            LastName = "Name"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/auth/profile", updateRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<UserDto>>(content, _jsonOptions);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.FirstName.Should().Be("Updated");
        apiResponse.Data.LastName.Should().Be("Name");
    }

    [Fact]
    public async Task ChangePassword_WithValidData_ShouldReturnSuccess()
    {
        // Arrange - First register and login to get token
        var registerRequest = new RegisterRequest
        {
            Username = "passworduser",
            Email = "password@example.com",
            Password = "OriginalPassword123!",
            FirstName = "Password",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "passworduser",
            Password = "OriginalPassword123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(loginContent, _jsonOptions);

        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse!.Data!.AccessToken);

        var changePasswordRequest = new ChangePasswordRequest
        {
            CurrentPassword = "OriginalPassword123!",
            NewPassword = "NewPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/change-password", changePasswordRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<string>>(content, _jsonOptions);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();

        // Verify new password works
        var newLoginRequest = new LoginRequest
        {
            UsernameOrEmail = "passworduser",
            Password = "NewPassword123!"
        };

        var newLoginResponse = await _client.PostAsJsonAsync("/api/auth/login", newLoginRequest);
        newLoginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Logout_WithValidToken_ShouldReturnSuccess()
    {
        // Arrange - First register and login to get token
        var registerRequest = new RegisterRequest
        {
            Username = "logoutuser",
            Email = "logout@example.com",
            Password = "LogoutPassword123!",
            FirstName = "Logout",
            LastName = "User"
        };
        
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        
        var loginRequest = new LoginRequest
        {
            UsernameOrEmail = "logoutuser",
            Password = "LogoutPassword123!"
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<ApiResponse<AuthResponse>>(loginContent, _jsonOptions);

        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse!.Data!.AccessToken);

        // Act
        var response = await _client.PostAsync("/api/auth/logout", null);

        // Debug: Check response content if not OK
        if (response.StatusCode != HttpStatusCode.OK)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Logout failed with status: {response.StatusCode}");
            Console.WriteLine($"Error content: {errorContent}");
        }

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var apiResponse = JsonSerializer.Deserialize<ApiResponse<string>>(content, _jsonOptions);
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();

        // Verify token is invalidated
        var profileResponse = await _client.GetAsync("/api/auth/profile");
        profileResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}