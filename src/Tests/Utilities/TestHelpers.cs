using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Data;

namespace OKX.Cosmos.Tests.Utilities;

/// <summary>
/// Helper methods for common test operations
/// </summary>
public static class TestHelpers
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    /// <summary>
    /// Authenticates a user and returns the access token
    /// </summary>
    public static async Task<string> AuthenticateUserAsync(HttpClient client, string? email = null, string? password = null)
    {
        // Register a new user if no credentials provided
        if (email == null || password == null)
        {
            var registerDto = TestDataBuilder.Users.ValidRegisterRequest();
            var registerResponse = await client.PostAsJsonAsync("/api/auth/register", registerDto);
            registerResponse.EnsureSuccessStatusCode();
            
            var authResponse = await registerResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
            return authResponse!.Data!.AccessToken;
        }

        // Login with provided credentials
        var loginDto = new LoginRequest { UsernameOrEmail = email, Password = password };
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", loginDto);
        loginResponse.EnsureSuccessStatusCode();
        
        var loginAuthResponse = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        return loginAuthResponse!.Data!.AccessToken;
    }

    /// <summary>
    /// Sets the authorization header for the HTTP client
    /// </summary>
    public static void SetAuthorizationHeader(HttpClient client, string accessToken)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    /// <summary>
    /// Creates an authenticated HTTP client
    /// </summary>
    public static async Task<(HttpClient client, string token)> CreateAuthenticatedClientAsync(TestApplicationFactory<Program> factory)
    {
        var client = factory.CreateClient();
        var token = await AuthenticateUserAsync(client);
        SetAuthorizationHeader(client, token);
        return (client, token);
    }

    /// <summary>
    /// Creates a SignalR connection with authentication
    /// </summary>
    public static async Task<HubConnection> CreateAuthenticatedSignalRConnectionAsync(TestApplicationFactory<Program> factory, string hubPath = "/hubs/marketdata")
    {
        var client = factory.CreateClient();
        var token = await AuthenticateUserAsync(client);

        var connection = new HubConnectionBuilder()
            .WithUrl($"{client.BaseAddress?.ToString().TrimEnd('/')}{hubPath}", options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            })
            .Build();

        await connection.StartAsync();
        return connection;
    }

    /// <summary>
    /// Waits for a condition to be met with timeout
    /// </summary>
    public static async Task<bool> WaitForConditionAsync(Func<bool> condition, TimeSpan timeout, TimeSpan? interval = null)
    {
        var checkInterval = interval ?? TimeSpan.FromMilliseconds(100);
        var endTime = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < endTime)
        {
            if (condition())
                return true;

            await Task.Delay(checkInterval);
        }

        return false;
    }

    /// <summary>
    /// Waits for a condition to be met with timeout (async version)
    /// </summary>
    public static async Task<bool> WaitForConditionAsync(Func<Task<bool>> condition, TimeSpan timeout, TimeSpan? interval = null)
    {
        var checkInterval = interval ?? TimeSpan.FromMilliseconds(100);
        var endTime = DateTime.UtcNow.Add(timeout);

        while (DateTime.UtcNow < endTime)
        {
            if (await condition())
                return true;

            await Task.Delay(checkInterval);
        }

        return false;
    }

    /// <summary>
    /// Extracts error message from HTTP response
    /// </summary>
    public static async Task<string> GetErrorMessageAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        
        try
        {
            var errorResponse = JsonSerializer.Deserialize<ApiErrorResponse>(content, JsonOptions);
            return errorResponse?.Message ?? "Unknown error";
        }
        catch
        {
            return content;
        }
    }

    /// <summary>
    /// Validates that a response contains expected validation errors
    /// </summary>
    public static async Task<Dictionary<string, string[]>?> GetValidationErrorsAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        
        try
        {
            var errorResponse = JsonSerializer.Deserialize<ApiErrorResponse>(content, JsonOptions);
            return errorResponse?.ValidationErrors;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Creates a test database context with seeded data
    /// </summary>
    public static async Task SeedTestDataAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Add test users if not exists
        if (!context.Users.Any())
        {
            var testUsers = new[]
            {
                TestDataBuilder.Users.CreateTestUser("1"),
                TestDataBuilder.Users.CreateTestUser("2"),
                TestDataBuilder.Users.CreateTestUser("3")
            };

            context.Users.AddRange(testUsers);
            await context.SaveChangesAsync();
        }

        // Add test markets if not exists
        if (!context.Markets.Any())
        {
            var testMarkets = new[]
            {
                TestDataBuilder.Markets.CreateTestMarket("BTC-USDT", "BTC", "USDT"),
                TestDataBuilder.Markets.CreateTestMarket("ETH-USDT", "ETH", "USDT"),
                TestDataBuilder.Markets.CreateTestMarket("ADA-USDT", "ADA", "USDT")
            };

            context.Markets.AddRange(testMarkets);
            await context.SaveChangesAsync();

            // Add market stats for each market
            foreach (var market in testMarkets)
            {
                var marketStats = TestDataBuilder.Markets.CreateTestMarketData(market.Symbol);
                marketStats.MarketId = market.MarketId;
                context.MarketStats.Add(marketStats);
            }

            await context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Cleans up test data from database
    /// </summary>
    public static async Task CleanupTestDataAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

        // Remove test data in correct order (respecting foreign keys)
        context.WatchlistItems.RemoveRange(context.WatchlistItems);
        context.Watchlists.RemoveRange(context.Watchlists);
        context.Portfolios.RemoveRange(context.Portfolios);
        context.PriceAlerts.RemoveRange(context.PriceAlerts);
        context.Trades.RemoveRange(context.Trades);
        context.Candles1m.RemoveRange(context.Candles1m);
        context.Candles5m.RemoveRange(context.Candles5m);
        context.Candles1h.RemoveRange(context.Candles1h);
        context.MarketStats.RemoveRange(context.MarketStats);
        context.Markets.RemoveRange(context.Markets);
        context.Users.RemoveRange(context.Users);

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Generates a random string for test data
    /// </summary>
    public static string GenerateRandomString(int length = 8)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        return new string(Enumerable.Repeat(chars, length)
            .Select(s => s[Random.Shared.Next(s.Length)]).ToArray());
    }

    /// <summary>
    /// Generates a random email address
    /// </summary>
    public static string GenerateRandomEmail()
    {
        return $"test{GenerateRandomString(8)}@example.com";
    }

    /// <summary>
    /// Generates a random username
    /// </summary>
    public static string GenerateRandomUsername()
    {
        return $"user{GenerateRandomString(8)}";
    }

    /// <summary>
    /// Compares two decimal values with tolerance for floating point precision
    /// </summary>
    public static bool AreDecimalsEqual(decimal value1, decimal value2, decimal tolerance = 0.01m)
    {
        return Math.Abs(value1 - value2) <= tolerance;
    }

    /// <summary>
    /// Compares two DateTime values with tolerance
    /// </summary>
    public static bool AreDatesEqual(DateTime date1, DateTime date2, TimeSpan? tolerance = null)
    {
        var defaultTolerance = tolerance ?? TimeSpan.FromSeconds(1);
        return Math.Abs((date1 - date2).TotalMilliseconds) <= defaultTolerance.TotalMilliseconds;
    }

    /// <summary>
    /// Creates a mock HTTP response for testing
    /// </summary>
    public static HttpResponseMessage CreateMockResponse<T>(T data, System.Net.HttpStatusCode statusCode = System.Net.HttpStatusCode.OK)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        var response = new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
        return response;
    }

    /// <summary>
    /// Validates JWT token structure (basic validation)
    /// </summary>
    public static bool IsValidJwtToken(string token)
    {
        if (string.IsNullOrEmpty(token))
            return false;

        var parts = token.Split('.');
        return parts.Length == 3 && parts.All(part => !string.IsNullOrEmpty(part));
    }

    /// <summary>
    /// Creates test query parameters for pagination
    /// </summary>
    public static string CreatePaginationQuery(int page = 1, int pageSize = 10, string? search = null, string? sortBy = null, string? sortOrder = null)
    {
        var parameters = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };

        if (!string.IsNullOrEmpty(search))
            parameters.Add($"search={Uri.EscapeDataString(search)}");

        if (!string.IsNullOrEmpty(sortBy))
            parameters.Add($"sortBy={Uri.EscapeDataString(sortBy)}");

        if (!string.IsNullOrEmpty(sortOrder))
            parameters.Add($"sortOrder={Uri.EscapeDataString(sortOrder)}");

        return "?" + string.Join("&", parameters);
    }

    /// <summary>
    /// Validates pagination response structure
    /// </summary>
    public static void ValidatePaginationResponse<T>(PaginatedResponse<T> response, int expectedPage, int expectedPageSize)
    {
        if (response == null)
            throw new ArgumentNullException(nameof(response));

        if (response.Pagination.CurrentPage != expectedPage)
            throw new InvalidOperationException($"Expected page {expectedPage}, got {response.Pagination.CurrentPage}");

        if (response.Pagination.PageSize != expectedPageSize)
            throw new InvalidOperationException($"Expected page size {expectedPageSize}, got {response.Pagination.PageSize}");

        if (response.Data == null)
            throw new InvalidOperationException("Response data is null");

        if (response.Data.Count() > expectedPageSize)
            throw new InvalidOperationException($"Response contains more items ({response.Data.Count()}) than page size ({expectedPageSize})");
    }
}