using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Hubs;

namespace OKX.Cosmos.Api.Services;

public interface IMarketDataService
{
    Task BroadcastMarketDataAsync(MarketDataDto marketData);
    Task BroadcastTradeAsync(TradeDto trade);
    Task BroadcastOrderBookAsync(OrderBookDto orderBook);
    Task<IEnumerable<MarketListDto>> GetTopMarketsAsync(int count = 10);
    Task<MarketDataDto?> GetMarketDataAsync(string symbol);
    Task<OrderBookDto?> GetOrderBookAsync(string symbol);
    Task<IEnumerable<TradeDto>> GetRecentTradesAsync(string symbol, int count = 50);
}

public class MarketDataService : IMarketDataService
{
    private readonly IHubContext<MarketDataHub> _hubContext;
    private readonly CosmosDbContext _context;
    private readonly ILogger<MarketDataService> _logger;
    private readonly IMemoryCache _cache;

    private static readonly TimeSpan MarketDataCacheDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan OrderBookCacheDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan TradesCacheDuration = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan TopMarketsCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CandleCacheDuration = TimeSpan.FromMinutes(5);

    public MarketDataService(
        IHubContext<MarketDataHub> hubContext,
        CosmosDbContext context,
        ILogger<MarketDataService> logger,
        IMemoryCache cache)
    {
        _hubContext = hubContext;
        _context = context;
        _logger = logger;
        _cache = cache;
    }

    public async Task BroadcastMarketDataAsync(MarketDataDto marketData)
    {
        try
        {
            // Send to specific market group
            await _hubContext.Clients.Group($"market_{marketData.Symbol}")
                .SendAsync("MarketDataUpdate", marketData);

            // Send to all markets group
            await _hubContext.Clients.Group("all_markets")
                .SendAsync("MarketDataUpdate", marketData);

            _logger.LogDebug("Broadcasted market data for {Symbol}", marketData.Symbol);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting market data for {Symbol}", marketData.Symbol);
        }
    }

    public async Task BroadcastTradeAsync(TradeDto trade)
    {
        try
        {
            await _hubContext.Clients.Group($"market_{trade.Symbol}")
                .SendAsync("TradeUpdate", trade);

            _logger.LogDebug("Broadcasted trade for {Symbol}: {Price} x {Qty}", 
                trade.Symbol, trade.Price, trade.Qty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting trade for {Symbol}", trade.Symbol);
        }
    }

    public async Task BroadcastOrderBookAsync(OrderBookDto orderBook)
    {
        try
        {
            await _hubContext.Clients.Group($"market_{orderBook.Symbol}")
                .SendAsync("OrderBookUpdate", orderBook);

            _logger.LogDebug("Broadcasted order book for {Symbol}", orderBook.Symbol);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error broadcasting order book for {Symbol}", orderBook.Symbol);
        }
    }

    public async Task<IEnumerable<MarketListDto>> GetTopMarketsAsync(int count = 10)
    {
        var cacheKey = $"top_markets_{count}";
        
        if (_cache.TryGetValue(cacheKey, out IEnumerable<MarketListDto>? cachedMarkets))
        {
            _logger.LogDebug("Retrieved top markets from cache");
            return cachedMarkets!;
        }

        try
        {
            var markets = await _context.Markets
                .Include(m => m.MarketStats)
                .Where(m => m.MarketStats != null)
                .OrderByDescending(m => m.MarketStats!.Volume24h)
                .Take(count)
                .Select(m => new MarketListDto
                {
                    MarketId = m.MarketId,
                    Symbol = m.Symbol,
                    BaseAsset = m.BaseAsset,
                    QuoteAsset = m.QuoteAsset,
                    Status = m.Status ?? "active",
                    Stats = new MarketStatsDto
                    {
                        LastPrice = m.MarketStats!.LastPrice,
                        Change24h = m.MarketStats.Change24h,
                        High24h = m.MarketStats.High24h,
                        Low24h = m.MarketStats.Low24h,
                        Volume24h = m.MarketStats.Volume24h,
                        UpdatedAt = m.MarketStats.UpdatedAt
                    }
                })
                .ToListAsync();

            _cache.Set(cacheKey, markets, TopMarketsCacheDuration);
            _logger.LogDebug("Cached top markets for {Duration}", TopMarketsCacheDuration);
            
            return markets;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving top markets");
            return Enumerable.Empty<MarketListDto>();
        }
    }

    public async Task<MarketDataDto?> GetMarketDataAsync(string symbol)
    {
        var cacheKey = $"market_data_{symbol}";
        
        if (_cache.TryGetValue(cacheKey, out MarketDataDto? cachedData))
        {
            _logger.LogDebug("Retrieved market data for {Symbol} from cache", symbol);
            return cachedData;
        }

        try
        {
            var market = await _context.Markets
                .Include(m => m.MarketStats)
                .FirstOrDefaultAsync(m => m.Symbol == symbol);

            if (market?.MarketStats == null)
            {
                return null;
            }

            var marketData = new MarketDataDto
            {
                Symbol = market.Symbol,
                LastPrice = market.MarketStats.LastPrice,
                Change24h = market.MarketStats.Change24h,
                High24h = market.MarketStats.High24h,
                Low24h = market.MarketStats.Low24h,
                Volume24h = market.MarketStats.Volume24h,
                UpdatedAt = market.MarketStats.UpdatedAt
            };

            _cache.Set(cacheKey, marketData, MarketDataCacheDuration);
            _logger.LogDebug("Cached market data for {Symbol} for {Duration}", symbol, MarketDataCacheDuration);
            
            return marketData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving market data for {Symbol}", symbol);
            return null;
        }
    }

    public async Task<OrderBookDto?> GetOrderBookAsync(string symbol)
    {
        var cacheKey = $"order_book_{symbol}";
        
        if (_cache.TryGetValue(cacheKey, out OrderBookDto? cachedOrderBook))
        {
            _logger.LogDebug("Retrieved order book for {Symbol} from cache", symbol);
            return cachedOrderBook;
        }

        try
        {
            var orderBook = await _context.OrderBooks
                .FirstOrDefaultAsync(ob => ob.Symbol == symbol);

            if (orderBook == null)
            {
                return null;
            }

            var orderBookDto = new OrderBookDto
            {
                Symbol = orderBook.Symbol,
                Bids = orderBook.Bids,
                Asks = orderBook.Asks,
                UpdatedAt = orderBook.UpdatedAt
            };

            _cache.Set(cacheKey, orderBookDto, OrderBookCacheDuration);
            _logger.LogDebug("Cached order book for {Symbol} for {Duration}", symbol, OrderBookCacheDuration);
            
            return orderBookDto;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving order book for {Symbol}", symbol);
            return null;
        }
    }

    public async Task<IEnumerable<TradeDto>> GetRecentTradesAsync(string symbol, int count = 50)
    {
        var cacheKey = $"recent_trades_{symbol}_{count}";
        
        if (_cache.TryGetValue(cacheKey, out IEnumerable<TradeDto>? cachedTrades))
        {
            _logger.LogDebug("Retrieved recent trades for {Symbol} from cache", symbol);
            return cachedTrades!;
        }

        try
        {
            var trades = await _context.Trades
                .Where(t => t.Symbol == symbol)
                .OrderByDescending(t => t.Timestamp)
                .Take(count)
                .Select(t => new TradeDto
                {
                    Symbol = t.Symbol,
                    Price = t.Price,
                    Qty = t.Qty,
                    Side = t.Side,
                    Timestamp = t.Ts
                })
                .ToListAsync();

            _cache.Set(cacheKey, trades, TradesCacheDuration);
            _logger.LogDebug("Cached recent trades for {Symbol} for {Duration}", symbol, TradesCacheDuration);
            
            return trades;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving recent trades for {Symbol}", symbol);
            return Enumerable.Empty<TradeDto>();
        }
    }

    public async Task<List<MarketData>> GetMarketsAsync()
    {
        const string cacheKey = "markets_all";
        
        if (_cache.TryGetValue(cacheKey, out List<MarketData>? cachedMarkets))
        {
            _logger.LogInformation("Cache hit for markets data");
            return cachedMarkets!;
        }

        _logger.LogInformation("Cache miss for markets data, fetching from database");
        
        try
        {
            var markets = await _context.Markets
                .Include(m => m.MarketStats)
                .Select(m => new MarketData
                {
                    Symbol = m.Symbol,
                    BaseCurrency = m.BaseAsset,
                    QuoteCurrency = m.QuoteAsset,
                    LastPrice = m.MarketStats != null ? m.MarketStats.LastPrice : null,
                    PriceChange24h = m.MarketStats != null ? m.MarketStats.PriceChange24h : null,
                    Volume24h = m.MarketStats != null ? m.MarketStats.Volume24h : null,
                    MarketCap = m.MarketStats != null ? m.MarketStats.Volume24h * m.MarketStats.LastPrice : null,
                    LastUpdated = m.MarketStats != null ? m.MarketStats.UpdatedAt : DateTime.UtcNow
                })
                .ToListAsync();

            _cache.Set(cacheKey, markets, MarketDataCacheDuration);
            return markets;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving markets data");
            return new List<MarketData>();
        }
    }

    public async Task<List<CandleData>> GetCandleDataAsync(string symbol, string timeframe)
    {
        var cacheKey = $"candles_{symbol}_{timeframe}";
        
        if (_cache.TryGetValue(cacheKey, out List<CandleData>? cachedCandles))
        {
            _logger.LogInformation("Cache hit for candle data: {Symbol} {Timeframe}", symbol, timeframe);
            return cachedCandles!;
        }

        _logger.LogInformation("Cache miss for candle data: {Symbol} {Timeframe}, fetching from database", symbol, timeframe);
        
        try
        {
            var market = await _context.Markets.FirstOrDefaultAsync(m => m.Symbol == symbol);
            if (market == null)
            {
                return new List<CandleData>();
            }

            List<CandleData> candles = new();

            switch (timeframe.ToLower())
            {
                case "1m":
                    var candles1m = await _context.Candles1m
                        .Where(c => c.MarketId == market.MarketId)
                        .OrderByDescending(c => c.Ts)
                        .Take(100)
                        .Select(c => new CandleData
                        {
                            Timestamp = c.Ts,
                            Open = c.Open ?? 0,
                            High = c.High ?? 0,
                            Low = c.Low ?? 0,
                            Close = c.Close ?? 0,
                            Volume = c.Volume ?? 0
                        })
                        .ToListAsync();
                    candles = candles1m.OrderBy(c => c.Timestamp).ToList();
                    break;
                    
                case "5m":
                    var candles5m = await _context.Candles5m
                        .Where(c => c.MarketId == market.MarketId)
                        .OrderByDescending(c => c.Ts)
                        .Take(100)
                        .Select(c => new CandleData
                        {
                            Timestamp = c.Ts,
                            Open = c.Open ?? 0,
                            High = c.High ?? 0,
                            Low = c.Low ?? 0,
                            Close = c.Close ?? 0,
                            Volume = c.Volume ?? 0
                        })
                        .ToListAsync();
                    candles = candles5m.OrderBy(c => c.Timestamp).ToList();
                    break;
                    
                case "1h":
                default:
                    var candles1h = await _context.Candles1h
                        .Where(c => c.MarketId == market.MarketId)
                        .OrderByDescending(c => c.Ts)
                        .Take(100)
                        .Select(c => new CandleData
                        {
                            Timestamp = c.Ts,
                            Open = c.Open ?? 0,
                            High = c.High ?? 0,
                            Low = c.Low ?? 0,
                            Close = c.Close ?? 0,
                            Volume = c.Volume ?? 0
                        })
                        .ToListAsync();
                    candles = candles1h.OrderBy(c => c.Timestamp).ToList();
                    break;
            }

            _cache.Set(cacheKey, candles, CandleCacheDuration);
            return candles;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving candle data for {Symbol} {Timeframe}", symbol, timeframe);
            return new List<CandleData>();
        }
    }
}