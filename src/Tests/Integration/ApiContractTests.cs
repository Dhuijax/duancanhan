using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Controllers;
using Xunit;

namespace OKX.Cosmos.Tests.Integration;

/// <summary>
/// Tests to ensure API contract standardization and consistent response formats
/// </summary>
public class ApiContractTests : IClassFixture<TestApplicationFactory<Program>>
{
    private readonly TestApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public ApiContractTests(TestApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    [Theory]
    [InlineData("/api/auth/register", "POST")]
    [InlineData("/api/auth/login", "POST")]
    [InlineData("/api/auth/refresh", "POST")]
    [InlineData("/api/markets", "GET")]
    [InlineData("/api/markets/BTC-USDT", "GET")]
    [InlineData("/api/markets/BTC-USDT/candles", "GET")]
    [InlineData("/api/markets/BTC-USDT/trades", "GET")]
    [InlineData("/api/markets/BTC-USDT/orderbook", "GET")]
    [InlineData("/api/markets/BTC-USDT/stats", "GET")]
    public async Task ApiEndpoints_ShouldReturnStandardizedResponseFormat(string endpoint, string method)
    {
        // Arrange
        HttpResponseMessage response;
        
        if (method == "GET")
        {
            // Act
            response = await _client.GetAsync(endpoint);
        }
        else
        {
            // For POST endpoints that require authentication, we'll test with invalid data
            // to ensure error responses are also standardized
            var invalidData = new { };
            response = await _client.PostAsJsonAsync(endpoint, invalidData);
        }

        // Assert
        response.Should().NotBeNull();
        response.Content.Should().NotBeNull();
        
        var contentType = response.Content.Headers.ContentType?.MediaType;
        contentType.Should().Be("application/json", "All API responses should be JSON");

        var content = await response.Content.ReadAsStringAsync();
        content.Should().NotBeNullOrEmpty();

        // Verify JSON is valid
        var jsonDocument = JsonDocument.Parse(content);
        jsonDocument.Should().NotBeNull();

        // Check for standard response structure
        var root = jsonDocument.RootElement;
        
        if (response.IsSuccessStatusCode)
        {
            // Success responses should have consistent structure
            if (endpoint.Contains("/api/markets") && method == "GET")
            {
                // Market endpoints return data directly or wrapped in ApiResponse
                root.ValueKind.Should().BeOneOf(JsonValueKind.Array, JsonValueKind.Object);
            }
            else
            {
                // Other success responses should be wrapped in ApiResponse
                root.TryGetProperty("success", out var successProp).Should().BeTrue();
                successProp.GetBoolean().Should().BeTrue();
                root.TryGetProperty("data", out _).Should().BeTrue();
            }
        }
        else
        {
            // Error responses should have consistent structure
            root.TryGetProperty("success", out var successProp).Should().BeTrue();
            successProp.GetBoolean().Should().BeFalse();
            root.TryGetProperty("message", out _).Should().BeTrue();
        }
    }

    [Fact]
    public async Task AuthenticationEndpoints_ShouldReturnConsistentAuthResponse()
    {
        // Arrange
        var registerRequest = new RegisterRequest
        {
            Username = "contracttest",
            Email = "contracttest@example.com",
            Password = "ContractTest123!",
            FirstName = "Contract",
            LastName = "Test"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var authResponse = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        authResponse.Should().NotBeNull();
        authResponse!.Success.Should().BeTrue();
        authResponse.Data.Should().NotBeNull();
        authResponse.Data!.AccessToken.Should().NotBeNullOrEmpty();
        authResponse.Data.RefreshToken.Should().NotBeNullOrEmpty();
        authResponse.Data.User.Should().NotBeNull();
        authResponse.Data.User.Username.Should().Be("contracttest");
        authResponse.Data.User.Email.Should().Be("contracttest@example.com");
    }

    [Fact]
    public async Task MarketDataEndpoints_ShouldReturnConsistentMarketResponse()
    {
        // Act
        var response = await _client.GetAsync("/api/markets");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<MarketListResponseDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Markets.Should().HaveCountGreaterThan(0);

        foreach (var market in apiResponse.Data.Markets)
        {
            // Verify all required properties are present
            market.Symbol.Should().NotBeNullOrEmpty();
            market.BaseAsset.Should().NotBeNullOrEmpty();
            market.QuoteAsset.Should().NotBeNullOrEmpty();
            market.Stats.Should().NotBeNull();
            market.Stats!.LastPrice.Should().BeGreaterOrEqualTo(0);
            market.Stats.Volume24h.Should().BeGreaterOrEqualTo(0);
            market.Stats.Change24h.Should().NotBeNull();
            market.Stats.High24h.Should().BeGreaterOrEqualTo(0);
            market.Stats.Low24h.Should().BeGreaterOrEqualTo(0);
            market.Status.Should().NotBeNullOrEmpty();
        }
    }

    [Fact]
    public async Task ErrorResponses_ShouldHaveConsistentFormat()
    {
        // Act - Request non-existent market
        var response = await _client.GetAsync("/api/markets/INVALID-SYMBOL");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
        errorResponse.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task ValidationErrorResponses_ShouldHaveConsistentFormat()
    {
        // Arrange - Invalid registration data
        var invalidRequest = new RegisterRequest
        {
            Username = "", // Invalid: empty username
            Email = "invalid-email", // Invalid: not a valid email
            Password = "123", // Invalid: too short
            FirstName = "",
            LastName = ""
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", invalidRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
        errorResponse.StatusCode.Should().Be(400);
        
        // Validation errors should include details
        if (errorResponse.ValidationErrors != null)
        {
            errorResponse.ValidationErrors.Should().NotBeEmpty();
        }
    }

    [Fact]
    public async Task PaginatedResponses_ShouldHaveConsistentFormat()
    {
        // Act
        var response = await _client.GetAsync("/api/markets?page=1&pageSize=1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        // Check if response is paginated or simple list
        var content = await response.Content.ReadAsStringAsync();
        var jsonDocument = JsonDocument.Parse(content);
        var root = jsonDocument.RootElement;

        if (root.TryGetProperty("data", out var dataProp))
        {
            // Paginated response format
            root.TryGetProperty("totalCount", out _).Should().BeTrue();
            root.TryGetProperty("page", out _).Should().BeTrue();
            root.TryGetProperty("pageSize", out _).Should().BeTrue();
            root.TryGetProperty("totalPages", out _).Should().BeTrue();
            dataProp.ValueKind.Should().Be(JsonValueKind.Array);
        }
        else
        {
            // Simple list format
            root.ValueKind.Should().Be(JsonValueKind.Array);
        }
    }

    [Fact]
    public async Task CandleDataResponse_ShouldHaveConsistentFormat()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/candles?interval=1h&limit=5");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<CandleDto>>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();

        if (apiResponse.Data!.Any())
        {
            foreach (var candle in apiResponse.Data)
            {
                // Verify OHLCV data structure
                candle.Symbol.Should().Be("BTC-USDT");
                candle.Open.Should().BeGreaterThan(0);
                candle.High.Should().BeGreaterThan(0);
                candle.Low.Should().BeGreaterThan(0);
                candle.Close.Should().BeGreaterThan(0);
                candle.Volume.Should().BeGreaterOrEqualTo(0);
                candle.Ts.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
                
                // OHLC validation (only if values are not null)
                if (candle.High.HasValue && candle.Open.HasValue)
                    candle.High.Value.Should().BeGreaterOrEqualTo(candle.Open.Value);
                if (candle.High.HasValue && candle.Close.HasValue)
                    candle.High.Value.Should().BeGreaterOrEqualTo(candle.Close.Value);
                if (candle.High.HasValue && candle.Low.HasValue)
                    candle.High.Value.Should().BeGreaterOrEqualTo(candle.Low.Value);
                if (candle.Low.HasValue && candle.Open.HasValue)
                    candle.Low.Value.Should().BeLessOrEqualTo(candle.Open.Value);
                if (candle.Low.HasValue && candle.Close.HasValue)
                    candle.Low.Value.Should().BeLessOrEqualTo(candle.Close.Value);
            }
        }
    }

    [Fact]
    public async Task OrderBookResponse_ShouldHaveConsistentFormat()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/orderbook?depth=5");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<OrderBookDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        
        var orderBook = apiResponse.Data!;
        orderBook.Symbol.Should().Be("BTC-USDT");
        orderBook.Bids.Should().NotBeNull();
        orderBook.Asks.Should().NotBeNull();
        orderBook.Ts.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));

        // Verify bid/ask structure
        foreach (var bid in orderBook.Bids)
        {
            bid.Price.Should().BeGreaterThan(0);
            bid.Size.Should().BeGreaterThan(0);
        }

        foreach (var ask in orderBook.Asks)
        {
            ask.Price.Should().BeGreaterThan(0);
            ask.Size.Should().BeGreaterThan(0);
        }

        // Bids should be sorted descending, asks ascending
        if (orderBook.Bids.Count > 1)
        {
            for (int i = 1; i < orderBook.Bids.Count; i++)
            {
                orderBook.Bids[i].Price.Should().BeLessOrEqualTo(orderBook.Bids[i - 1].Price);
            }
        }

        if (orderBook.Asks.Count > 1)
        {
            for (int i = 1; i < orderBook.Asks.Count; i++)
            {
                orderBook.Asks[i].Price.Should().BeGreaterOrEqualTo(orderBook.Asks[i - 1].Price);
            }
        }
    }

    [Fact]
    public async Task ResponseHeaders_ShouldBeConsistent()
    {
        // Act
        var response = await _client.GetAsync("/api/markets");

        // Assert
        response.Headers.Should().NotBeNull();
        
        // Check for security headers
        response.Headers.Should().ContainKey("X-Content-Type-Options");
        response.Headers.Should().ContainKey("X-Frame-Options");
        
        // Check content type
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        response.Content.Headers.ContentType?.CharSet.Should().Be("utf-8");
    }
}