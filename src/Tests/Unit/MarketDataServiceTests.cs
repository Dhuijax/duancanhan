using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using OKX.Cosmos.Api.Services;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Hubs;
using Microsoft.AspNetCore.SignalR;
using Xunit;

namespace OKX.Cosmos.Tests.Unit;

public class MarketDataServiceTests : IDisposable
{
    private readonly CosmosDbContext _context;
    private readonly Mock<IHubContext<MarketDataHub>> _hubContextMock;
    private readonly Mock<ILogger<MarketDataService>> _loggerMock;
    private readonly IMemoryCache _memoryCache;
    private readonly MarketDataService _marketDataService;

    public MarketDataServiceTests()
    {
        var options = new DbContextOptionsBuilder<CosmosDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new CosmosDbContext(options);
        _hubContextMock = new Mock<IHubContext<MarketDataHub>>();
        _loggerMock = new Mock<ILogger<MarketDataService>>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());

        _marketDataService = new MarketDataService(
            _hubContextMock.Object,
            _context,
            _loggerMock.Object,
            _memoryCache);

        SeedTestData();
    }

    private void SeedTestData()
    {
        var market = new Market
        {
            MarketId = 1,
            Symbol = "BTC-USDT",
            BaseAsset = "BTC",
            QuoteAsset = "USDT",
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        var marketStats = new MarketStats
        {
            MarketId = 1,
            LastPrice = 45000m,
            Change24h = 1000m,
            High24h = 46000m,
            Low24h = 44000m,
            Volume24h = 1000000m,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Markets.Add(market);
        _context.MarketStats.Add(marketStats);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GetMarketDataAsync_WithValidSymbol_ShouldReturnMarketData()
    {
        // Act
        var result = await _marketDataService.GetMarketDataAsync("BTC-USDT");

        // Assert
        result.Should().NotBeNull();
        result!.Symbol.Should().Be("BTC-USDT");
        result.LastPrice.Should().Be(45000m);
        result.Change24h.Should().Be(1000m);
        result.High24h.Should().Be(46000m);
        result.Low24h.Should().Be(44000m);
        result.Volume24h.Should().Be(1000000m);
    }

    [Fact]
    public async Task GetMarketDataAsync_WithInvalidSymbol_ShouldReturnNull()
    {
        // Act
        var result = await _marketDataService.GetMarketDataAsync("INVALID-SYMBOL");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetTopMarketsAsync_ShouldReturnMarkets()
    {
        // Act
        var result = await _marketDataService.GetTopMarketsAsync(10);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCountGreaterThan(0);
        var firstMarket = result.First();
        firstMarket.Symbol.Should().Be("BTC-USDT");
        firstMarket.Stats.Should().NotBeNull();
        firstMarket.Stats.LastPrice.Should().Be(45000m);
    }

    [Fact]
    public async Task BroadcastMarketDataAsync_ShouldNotThrow()
    {
        // Arrange
        var marketData = new MarketDataDto
        {
            Symbol = "BTC-USDT",
            LastPrice = 45000m,
            Change24h = 1000m,
            UpdatedAt = DateTime.UtcNow
        };

        var mockClients = new Mock<IHubClients>();
        var mockGroup = new Mock<IClientProxy>();
        
        _hubContextMock.Setup(h => h.Clients).Returns(mockClients.Object);
        mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(mockGroup.Object);

        // Act & Assert
        var act = async () => await _marketDataService.BroadcastMarketDataAsync(marketData);
        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task GetRecentTradesAsync_WithValidSymbol_ShouldReturnEmptyList()
    {
        // Act
        var result = await _marketDataService.GetRecentTradesAsync("BTC-USDT", 50);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty(); // No trades seeded in test data
    }

    [Fact]
    public async Task GetOrderBookAsync_WithValidSymbol_ShouldReturnNull()
    {
        // Act
        var result = await _marketDataService.GetOrderBookAsync("BTC-USDT");

        // Assert
        result.Should().BeNull(); // No order book data seeded
    }

    public void Dispose()
    {
        _context.Dispose();
        _memoryCache.Dispose();
    }
}