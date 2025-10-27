using Microsoft.EntityFrameworkCore;
using System.Linq;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Worker.Ingestion;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IOKXApiService _okxApiService;
    private readonly IOKXWebSocketService _webSocketService;

    public Worker(
        ILogger<Worker> logger, 
        IServiceProvider serviceProvider,
        IOKXApiService okxApiService,
        IOKXWebSocketService webSocketService)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _okxApiService = okxApiService;
        _webSocketService = webSocketService;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OKX Data Ingestion Worker starting...");

        // Subscribe to WebSocket events
        _webSocketService.MarketDataReceived += OnMarketDataReceived;
        _webSocketService.TradeReceived += OnTradeReceived;
        _webSocketService.OrderBookReceived += OnOrderBookReceived;

        // Start WebSocket connection
        await _webSocketService.StartAsync(stoppingToken);

        // Initial data load
        await LoadInitialDataAsync(stoppingToken);

        // Subscribe to major trading pairs
        var majorPairs = new[] { "BTC-USDT", "ETH-USDT", "BNB-USDT", "ADA-USDT", "SOL-USDT" };
        foreach (var pair in majorPairs)
        {
            await _webSocketService.SubscribeToMarketDataAsync(pair);
            await _webSocketService.SubscribeToTradesAsync(pair);
            await _webSocketService.SubscribeToOrderBookAsync(pair);
            await Task.Delay(100, stoppingToken); // Rate limiting
        }

        // Periodic data refresh
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RefreshMarketStatsAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in periodic data refresh");
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
        }
    }

    private async Task LoadInitialDataAsync(CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Loading initial market data...");

            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

            // Load markets from OKX API
            var markets = await _okxApiService.GetMarketsAsync();
            
            foreach (var marketDto in markets.Take(50)) // Limit initial load
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var market = await context.Markets
                    .FirstOrDefaultAsync(m => m.Symbol == marketDto.Symbol, cancellationToken);

                if (market == null)
                {
                    await EnsureAssetExistsAsync(context, marketDto.BaseAsset);
                    await EnsureAssetExistsAsync(context, marketDto.QuoteAsset);

                    market = new Market
                    {
                        Symbol = marketDto.Symbol,
                        BaseAsset = marketDto.BaseAsset,
                        QuoteAsset = marketDto.QuoteAsset,
                        Status = marketDto.Status,
                        Exchange = "OKX"
                    };

                    context.Markets.Add(market);
                    await context.SaveChangesAsync(cancellationToken);
                }

                await LoadInitialCandleDataAsync(context, market, cancellationToken);
            }

            _logger.LogInformation("Initial market data loaded successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading initial data");
        }
    }

    private async Task EnsureAssetExistsAsync(CosmosDbContext context, string symbol)
    {
        var existingAsset = await context.Assets
            .FirstOrDefaultAsync(a => a.Symbol == symbol);

        if (existingAsset == null)
        {
            var asset = new Asset
            {
                Symbol = symbol,
                Name = symbol // Could be enhanced with actual asset names
            };

            context.Assets.Add(asset);
        }
    }

    private async Task LoadInitialCandleDataAsync(CosmosDbContext context, Market market, CancellationToken cancellationToken)
    {
        try
        {
            var symbol = market.Symbol;

            var candles1m = (await _okxApiService.GetCandlesAsync(symbol, "1m", 60)).ToList();
            if (candles1m.Any())
            {
                var earliestTs = candles1m.Min(c => c.Ts);
                var existingTimestamps = await context.Candles1m
                    .Where(c => c.MarketId == market.MarketId && c.Ts >= earliestTs)
                    .Select(c => c.Ts)
                    .ToListAsync(cancellationToken);
                var existingSet = existingTimestamps.ToHashSet();

                foreach (var candleDto in candles1m.OrderBy(c => c.Ts))
                {
                    if (existingSet.Contains(candleDto.Ts))
                    {
                        continue;
                    }

                    context.Candles1m.Add(new Candle1m
                    {
                        MarketId = market.MarketId,
                        Ts = candleDto.Ts,
                        Open = candleDto.Open,
                        High = candleDto.High,
                        Low = candleDto.Low,
                        Close = candleDto.Close,
                        Volume = candleDto.Volume,
                        TradesCount = candleDto.TradesCount
                    });
                }
            }

            var candles1h = (await _okxApiService.GetCandlesAsync(symbol, "1h", 24)).ToList();
            if (candles1h.Any())
            {
                var earliestTs = candles1h.Min(c => c.Ts);
                var existingTimestamps = await context.Candles1h
                    .Where(c => c.MarketId == market.MarketId && c.Ts >= earliestTs)
                    .Select(c => c.Ts)
                    .ToListAsync(cancellationToken);
                var existingSet = existingTimestamps.ToHashSet();

                foreach (var candleDto in candles1h.OrderBy(c => c.Ts))
                {
                    if (existingSet.Contains(candleDto.Ts))
                    {
                        continue;
                    }

                    context.Candles1h.Add(new Candle1h
                    {
                        MarketId = market.MarketId,
                        Ts = candleDto.Ts,
                        Open = candleDto.Open,
                        High = candleDto.High,
                        Low = candleDto.Low,
                        Close = candleDto.Close,
                        Volume = candleDto.Volume,
                        TradesCount = candleDto.TradesCount
                    });
                }
            }

            if (context.ChangeTracker.HasChanges())
            {
                await context.SaveChangesAsync(cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading initial candle data for {Symbol}", market.Symbol);
        }
    }

    private async Task RefreshMarketStatsAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

            var markets = await context.Markets.Take(20).ToListAsync(cancellationToken);

            foreach (var market in markets)
            {
                if (cancellationToken.IsCancellationRequested) break;

                var stats = await _okxApiService.GetMarketStatsAsync(market.Symbol);
                
                var existingStats = await context.MarketStats
                    .FirstOrDefaultAsync(s => s.MarketId == market.MarketId, cancellationToken);

                if (existingStats == null)
                {
                    existingStats = new MarketStats { MarketId = market.MarketId };
                    context.MarketStats.Add(existingStats);
                }

                existingStats.LastPrice = stats.LastPrice;
                existingStats.Change24h = stats.Change24h;
                existingStats.High24h = stats.High24h;
                existingStats.Low24h = stats.Low24h;
                existingStats.Volume24h = stats.Volume24h;
                existingStats.UpdatedAt = DateTime.UtcNow;
            }

            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refreshing market stats");
        }
    }

    private async void OnMarketDataReceived(object? sender, Shared.DTOs.MarketDataDto marketData)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

            var market = await context.Markets.FirstOrDefaultAsync(m => m.Symbol == marketData.Symbol);
            if (market == null) return;

            var stats = await context.MarketStats.FirstOrDefaultAsync(s => s.MarketId == market.MarketId);
            if (stats == null)
            {
                stats = new MarketStats { MarketId = market.MarketId };
                context.MarketStats.Add(stats);
            }

            stats.LastPrice = marketData.LastPrice;
            stats.Change24h = marketData.Change24h;
            stats.High24h = marketData.High24h;
            stats.Low24h = marketData.Low24h;
            stats.Volume24h = marketData.Volume24h;
            stats.UpdatedAt = DateTime.UtcNow;

            await context.SaveChangesAsync();
            _logger.LogDebug("Updated market stats for {Symbol}", marketData.Symbol);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing market data for {Symbol}", marketData.Symbol);
        }
    }

    private async void OnTradeReceived(object? sender, Shared.DTOs.TradeDto trade)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

            var market = await context.Markets.FirstOrDefaultAsync(m => m.Symbol == trade.Symbol);
            if (market == null) return;

            var tradeEntity = new Trade
            {
                MarketId = market.MarketId,
                TradeId = trade.TradeId,
                Symbol = trade.Symbol,
                Price = trade.Price,
                Qty = trade.Qty,
                Side = trade.Side,
                Ts = trade.Ts
            };

            context.Trades.Add(tradeEntity);
            await context.SaveChangesAsync();
            
            _logger.LogDebug("Saved trade for {Symbol}: {Price} x {Qty}", trade.Symbol, trade.Price, trade.Qty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing trade for {Symbol}", trade.Symbol);
        }
    }

    private async void OnOrderBookReceived(object? sender, Shared.DTOs.OrderBookDto orderBook)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

            var market = await context.Markets.FirstOrDefaultAsync(m => m.Symbol == orderBook.Symbol);
            if (market == null) return;

            var snapshot = new OrderBookSnapshot
            {
                MarketId = market.MarketId,
                Ts = orderBook.Ts,
                Level = 20,
                Bids = System.Text.Json.JsonSerializer.Serialize(orderBook.Bids.Select(b => new[] { b.Price, b.Size }).ToArray()),
                Asks = System.Text.Json.JsonSerializer.Serialize(orderBook.Asks.Select(a => new[] { a.Price, a.Size }).ToArray())
            };

            context.OrderBookSnapshots.Add(snapshot);
            await context.SaveChangesAsync();
            
            _logger.LogDebug("Saved order book snapshot for {Symbol}", orderBook.Symbol);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing order book for {Symbol}", orderBook.Symbol);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("OKX Data Ingestion Worker stopping...");
        
        await _webSocketService.StopAsync(cancellationToken);
        
        await base.StopAsync(cancellationToken);
    }
}





