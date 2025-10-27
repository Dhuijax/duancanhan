using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Controllers;
using Xunit;

namespace OKX.Cosmos.Tests.Integration;

public class MarketDataIntegrationTests : IClassFixture<TestApplicationFactory<Program>>
{
    private readonly TestApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public MarketDataIntegrationTests(TestApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task GetMarkets_ShouldReturnMarketList()
    {
        // Act
        var response = await _client.GetAsync("/api/markets");

        // Debug: Always read response content first
        var responseContent = await response.Content.ReadAsStringAsync();

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"Response content: {responseContent}");
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<MarketListResponseDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Markets.Should().NotBeNull();
        apiResponse.Data.Markets.Should().HaveCountGreaterThan(0);
        
        var btcMarket = apiResponse.Data.Markets.FirstOrDefault(m => m.Symbol == "BTC-USDT");
        btcMarket.Should().NotBeNull();
        btcMarket!.BaseAsset.Should().Be("BTC");
        btcMarket.QuoteAsset.Should().Be("USDT");
    }

    [Fact]
    public async Task GetMarkets_WithBaseCurrencyFilter_ShouldReturnFilteredResults()
    {
        // Act
        var response = await _client.GetAsync("/api/markets?baseCurrency=BTC");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<MarketListResponseDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Markets.Should().NotBeNull();
        
        if (apiResponse.Data.Markets.Any())
        {
            apiResponse.Data.Markets.All(m => m.BaseAsset == "BTC").Should().BeTrue();
        }
    }

    [Fact]
    public async Task GetMarkets_WithQuoteCurrencyFilter_ShouldReturnFilteredResults()
    {
        // Act
        var response = await _client.GetAsync("/api/markets?quoteCurrency=USDT");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<MarketListResponseDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Markets.Should().NotBeNull();
        
        if (apiResponse.Data.Markets.Any())
        {
            apiResponse.Data.Markets.All(m => m.QuoteAsset == "USDT").Should().BeTrue();
        }
    }

    [Fact]
    public async Task GetMarket_WithValidSymbol_ShouldReturnMarketDetails()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<MarketDataDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Symbol.Should().Be("BTC-USDT");
        apiResponse.Data.LastPrice.Should().BeGreaterOrEqualTo(0);
        apiResponse.Data.Volume24h.Should().BeGreaterOrEqualTo(0);
    }

    [Fact]
    public async Task GetMarket_WithInvalidSymbol_ShouldReturnNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/INVALID-SYMBOL");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetCandles_WithValidSymbol_ShouldReturnCandleData()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/candles?interval=1h&limit=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<CandleDto>>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Should().HaveCountLessOrEqualTo(10);
        
        if (apiResponse.Data.Any())
        {
            var candle = apiResponse.Data.First();
            candle.Symbol.Should().Be("BTC-USDT");
            candle.Open.Should().BeGreaterOrEqualTo(0);
            candle.High.Should().BeGreaterOrEqualTo(0);
            candle.Low.Should().BeGreaterOrEqualTo(0);
            candle.Close.Should().BeGreaterOrEqualTo(0);
            candle.Volume.Should().BeGreaterOrEqualTo(0);
        }
    }

    [Fact]
    public async Task GetCandles_WithInvalidSymbol_ShouldReturnNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/INVALID-SYMBOL/candles");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetTrades_WithValidSymbol_ShouldReturnTradeData()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/trades?limit=5");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<TradeDto>>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Should().HaveCountLessOrEqualTo(5);
        
        if (apiResponse.Data.Any())
        {
            var trade = apiResponse.Data.First();
            trade.Symbol.Should().Be("BTC-USDT");
            trade.Price.Should().BeGreaterOrEqualTo(0);
            trade.Qty.Should().BeGreaterOrEqualTo(0);
            trade.Timestamp.Should().BeBefore(DateTime.UtcNow.AddMinutes(1));
        }
    }

    [Fact]
    public async Task GetOrderBook_WithValidSymbol_ShouldReturnOrderBookData()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/orderbook?depth=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<OrderBookDto>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Symbol.Should().Be("BTC-USDT");
        apiResponse.Data.Bids.Should().NotBeNull();
        apiResponse.Data.Asks.Should().NotBeNull();
        
        if (apiResponse.Data.Bids.Any())
        {
            var bid = apiResponse.Data.Bids.First();
            bid.Price.Should().BeGreaterOrEqualTo(0);
            bid.Size.Should().BeGreaterOrEqualTo(0);
        }
        
        if (apiResponse.Data.Asks.Any())
        {
            var ask = apiResponse.Data.Asks.First();
            ask.Price.Should().BeGreaterOrEqualTo(0);
            ask.Size.Should().BeGreaterOrEqualTo(0);
        }
    }

    [Fact]
    public async Task GetCandles_WithInvalidInterval_ShouldReturnBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/candles?interval=invalid");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetCandles_WithExcessiveLimit_ShouldReturnBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/candles?limit=2000");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetCandles_WithDateRange_ShouldReturnFilteredCandles()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-7);
        var endDate = DateTime.UtcNow.AddDays(-1);

        // Act
        var response = await _client.GetAsync(
            $"/api/markets/BTC-USDT/candles?interval=1h&startTime={startDate:yyyy-MM-ddTHH:mm:ssZ}&endTime={endDate:yyyy-MM-ddTHH:mm:ssZ}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<CandleDto>>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        
        if (apiResponse.Data!.Any())
        {
            apiResponse.Data.All(c => c.Ts >= startDate && c.Ts <= endDate).Should().BeTrue();
        }
    }

    [Fact]
    public async Task GetTrades_WithDateRange_ShouldReturnFilteredTrades()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddHours(-1);

        // Act
        var response = await _client.GetAsync(
            $"/api/markets/BTC-USDT/trades?startTime={startDate:yyyy-MM-ddTHH:mm:ssZ}&limit=10");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<List<TradeDto>>>();
        apiResponse.Should().NotBeNull();
        apiResponse!.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Should().HaveCountLessOrEqualTo(10);
        
        if (apiResponse.Data.Any())
        {
            apiResponse.Data.All(t => t.Timestamp >= startDate).Should().BeTrue();
        }
    }

    [Fact]
    public async Task GetOrderBook_WithInvalidDepth_ShouldReturnBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/api/markets/BTC-USDT/orderbook?depth=1000");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        
        var errorResponse = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        errorResponse.Should().NotBeNull();
        errorResponse!.Success.Should().BeFalse();
        errorResponse.Message.Should().NotBeNullOrEmpty();
    }
}