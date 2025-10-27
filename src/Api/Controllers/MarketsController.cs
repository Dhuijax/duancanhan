using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/[controller]")]
public class MarketsController : BaseApiController
{
    private readonly CosmosDbContext _context;
    private readonly ILogger<MarketsController> _logger;

    public MarketsController(CosmosDbContext context, ILogger<MarketsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Get list of available markets with optional filtering
    /// </summary>
    /// <param name="category">Filter by market category (spot, futures, options)</param>
    /// <param name="baseCurrency">Filter by base currency</param>
    /// <param name="quoteCurrency">Filter by quote currency</param>
    /// <param name="isActive">Filter by active status</param>
    /// <returns>List of markets</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<MarketListResponseDto>>> GetMarkets(
        [FromQuery] string? category = null,
        [FromQuery] string? baseCurrency = null,
        [FromQuery] string? quoteCurrency = null,
        [FromQuery] bool? isActive = null)
    {
        return await ExecuteAsync(async () =>
        {
            // Debug: Check total markets in database
            var totalMarkets = await _context.Markets.CountAsync();
            Console.WriteLine($"[DEBUG] Total markets in database: {totalMarkets}");
            _logger.LogInformation("Total markets in database: {TotalMarkets}", totalMarkets);

            var query = _context.Markets.Include(m => m.MarketStats).AsQueryable();

            if (!string.IsNullOrEmpty(baseCurrency))
                query = query.Where(m => m.BaseAsset.ToLower() == baseCurrency.ToLower());

            if (!string.IsNullOrEmpty(quoteCurrency))
                query = query.Where(m => m.QuoteAsset.ToLower() == quoteCurrency.ToLower());

            var markets = await query
                .Select(m => new MarketListDto
                {
                    MarketId = m.MarketId,
                    Symbol = m.Symbol,
                    BaseAsset = m.BaseAsset,
                    QuoteAsset = m.QuoteAsset,
                    Status = m.Status ?? "active",
                    Stats = m.MarketStats != null ? new MarketStatsDto
                    {
                        LastPrice = m.MarketStats.LastPrice,
                        Change24h = m.MarketStats.Change24h,
                        High24h = m.MarketStats.High24h,
                        Low24h = m.MarketStats.Low24h,
                        Volume24h = m.MarketStats.Volume24h,
                        UpdatedAt = m.MarketStats.UpdatedAt
                    } : null
                })
                .ToListAsync();

            var response = new MarketListResponseDto
            {
                Markets = markets,
                Total = markets.Count,
                LastUpdated = DateTime.UtcNow
            };

            _logger.LogInformation("Retrieved {Count} markets with filters: base={Base}, quote={Quote}",
                markets.Count, baseCurrency, quoteCurrency);

            return response;
        }, "Failed to retrieve markets");
    }

    /// <summary>
    /// Get detailed information for a specific market
    /// </summary>
    /// <param name="symbol">Market symbol (e.g., BTC-USDT)</param>
    /// <returns>Market details with current statistics</returns>
    [HttpGet("{symbol}")]
    public async Task<ActionResult<ApiResponse<MarketDataDto>>> GetMarket(string symbol)
    {
        return await ExecuteAsync(async () =>
        {
            var market = await _context.Markets
                .Include(m => m.MarketStats)
                .FirstOrDefaultAsync(m => m.Symbol == symbol);

            if (market == null)
            {
                _logger.LogWarning("Market {Symbol} not found", symbol);
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            var marketData = new MarketDataDto
            {
                Symbol = market.Symbol,
                LastPrice = market.MarketStats?.LastPrice ?? 0,
                Change24h = market.MarketStats?.Change24h ?? 0,
                High24h = market.MarketStats?.High24h ?? 0,
                Low24h = market.MarketStats?.Low24h ?? 0,
                Volume24h = market.MarketStats?.Volume24h ?? 0,
                UpdatedAt = market.MarketStats?.UpdatedAt ?? DateTime.UtcNow
            };

            _logger.LogInformation("Retrieved market data for {Symbol}", symbol);
            return marketData;
        }, "Failed to retrieve market data");
    }

    /// <summary>
    /// Get market statistics for a specific market
    /// </summary>
    /// <param name="symbol">Market symbol (e.g., BTC-USDT)</param>
    /// <returns>Market statistics</returns>
    [HttpGet("{symbol}/stats")]
    public async Task<ActionResult<ApiResponse<MarketStatsDto>>> GetMarketStats(string symbol)
    {
        return await ExecuteAsync(async () =>
        {
            var market = await _context.Markets
                .Include(m => m.MarketStats)
                .FirstOrDefaultAsync(m => m.Symbol == symbol);

            if (market == null)
            {
                _logger.LogWarning("Market {Symbol} not found", symbol);
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            var stats = new MarketStatsDto
            {
                LastPrice = market.MarketStats?.LastPrice ?? 0,
                Change24h = market.MarketStats?.Change24h ?? 0,
                High24h = market.MarketStats?.High24h ?? 0,
                Low24h = market.MarketStats?.Low24h ?? 0,
                Volume24h = market.MarketStats?.Volume24h ?? 0,
                UpdatedAt = market.MarketStats?.UpdatedAt ?? DateTime.UtcNow
            };

            _logger.LogInformation("Retrieved market stats for {Symbol}", symbol);
            return stats;
        }, "Failed to retrieve market statistics");
    }

    /// <summary>
    /// Get candlestick data for a market
    /// </summary>
    /// <param name="symbol">Market symbol</param>
    /// <param name="interval">Time interval (1m, 5m, 15m, 1h, 4h, 1d)</param>
    /// <param name="limit">Number of candles to return (max 1000)</param>
    /// <param name="startTime">Start time for historical data</param>
    /// <param name="endTime">End time for historical data</param>
    /// <returns>Candlestick data</returns>
    [HttpGet("{symbol}/candles")]
    public async Task<ActionResult<ApiResponse<List<CandleDto>>>> GetCandles(
        string symbol,
        [FromQuery] string interval = "1h",
        [FromQuery] int limit = 100,
        [FromQuery] DateTime? startTime = null,
        [FromQuery] DateTime? endTime = null)
    {
        return await ExecuteAsync(async () =>
        {
            // Validate limit
            if (limit <= 0 || limit > 1000)
            {
                throw new ArgumentException("Limit must be between 1 and 1000");
            }

            // Validate interval
            var validIntervals = new[] { "1m", "5m", "15m", "30m", "1h", "4h", "1d", "1w" };
            if (!validIntervals.Contains(interval))
            {
                throw new ArgumentException($"Invalid interval. Valid intervals: {string.Join(", ", validIntervals)}");
            }

            // Check if market exists
            var marketExists = await _context.Markets.AnyAsync(m => m.Symbol == symbol);
            if (!marketExists)
            {
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            // Get market ID
            var market = await _context.Markets.FirstOrDefaultAsync(m => m.Symbol == symbol);
            if (market == null)
            {
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            // Set default time range if not provided
            var end = endTime ?? DateTime.UtcNow;
            var start = startTime ?? end.AddDays(-1);

            // Get candles from appropriate table based on interval
            var candles = await GetCandlesFromTable(interval, market.MarketId, start, end, limit, symbol);

            _logger.LogInformation("Retrieved {Count} candles for {Symbol} with interval {Interval}",
                candles.Count(), symbol, interval);

            return candles;
        }, "Failed to retrieve candle data");
    }

    private async Task<List<CandleDto>> GetCandlesFromTable(
        string interval,
        int marketId, 
        DateTime start, 
        DateTime end, 
        int limit, 
        string symbol)
    {
        return interval switch
        {
            "1m" => await GetCandlesFromDbSet(_context.Candles1m, marketId, start, end, limit, symbol),
            "5m" => await GetCandlesFromDbSet(_context.Candles5m, marketId, start, end, limit, symbol),
            "1h" => await GetCandlesFromDbSet(_context.Candles1h, marketId, start, end, limit, symbol),
            _ => throw new ArgumentException($"Unsupported interval: {interval}")
        };
    }

    private async Task<List<CandleDto>> GetCandlesFromDbSet<T>(
        DbSet<T> candleSet, 
        int marketId, 
        DateTime start, 
        DateTime end, 
        int limit, 
        string symbol) where T : CandleBase
    {
        return await candleSet
            .Where(c => c.MarketId == marketId && c.Ts >= start && c.Ts <= end)
            .OrderByDescending(c => c.Ts)
            .Take(limit)
            .Select(c => new CandleDto
            {
                Symbol = symbol,
                Ts = c.Ts,
                Open = c.Open,
                High = c.High,
                Low = c.Low,
                Close = c.Close,
                Volume = c.Volume,
                TradesCount = c.TradesCount
            })
            .ToListAsync();
    }

    /// <summary>
    /// Get recent trades for a market
    /// </summary>
    /// <param name="symbol">Market symbol</param>
    /// <param name="limit">Number of trades to return (max 1000)</param>
    /// <param name="startTime">Start time for historical trades</param>
    /// <param name="endTime">End time for historical trades</param>
    /// <returns>Recent trades</returns>
    [HttpGet("{symbol}/trades")]
    public async Task<ActionResult<ApiResponse<List<TradeDto>>>> GetTrades(
        string symbol,
        [FromQuery] int limit = 100,
        [FromQuery] DateTime? startTime = null,
        [FromQuery] DateTime? endTime = null)
    {
        return await ExecuteAsync(async () =>
        {
            // Validate limit
            if (limit <= 0 || limit > 1000)
            {
                throw new ArgumentException("Limit must be between 1 and 1000");
            }

            // Check if market exists
            var marketExists = await _context.Markets.AnyAsync(m => m.Symbol == symbol);
            if (!marketExists)
            {
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            var query = _context.Trades
                .Where(t => t.Symbol == symbol);

            if (startTime.HasValue)
                query = query.Where(t => t.Ts >= startTime.Value);

            if (endTime.HasValue)
                query = query.Where(t => t.Ts <= endTime.Value);

            var trades = await query
                .OrderByDescending(t => t.Ts)
                .Take(limit)
                .Select(t => new TradeDto
                {
                    TradeId = t.TradeId,
                    Symbol = t.Symbol,
                    Price = t.Price,
                    Qty = t.Qty,
                    Side = t.Side,
                    Timestamp = t.Timestamp,
                    Ts = t.Ts
                })
                .ToListAsync();

            _logger.LogInformation("Retrieved {Count} trades for {Symbol}", trades.Count, symbol);
            return trades;
        }, "Failed to retrieve trade data");
    }

    /// <summary>
    /// Get order book data for a market
    /// </summary>
    /// <param name="symbol">Market symbol</param>
    /// <param name="depth">Order book depth (5, 10, 20, 50, 100, 500)</param>
    /// <returns>Order book with bids and asks</returns>
    [HttpGet("{symbol}/orderbook")]
    public async Task<ActionResult<ApiResponse<OrderBookDto>>> GetOrderBook(
        string symbol,
        [FromQuery] int depth = 20)
    {
        return await ExecuteAsync(async () =>
        {
            // Validate depth
            var validDepths = new[] { 5, 10, 20, 50, 100, 500 };
            if (!validDepths.Contains(depth))
            {
                throw new ArgumentException($"Invalid depth. Valid depths: {string.Join(", ", validDepths)}");
            }

            // Check if market exists
            var marketExists = await _context.Markets.AnyAsync(m => m.Symbol == symbol);
            if (!marketExists)
            {
                throw new KeyNotFoundException($"Market {symbol} not found");
            }

            // Get order book data
            var orderBookData = await _context.OrderBooks
                .Where(ob => ob.Symbol == symbol)
                .OrderByDescending(ob => ob.UpdatedAt)
                .FirstOrDefaultAsync();

            if (orderBookData == null)
            {
                return new OrderBookDto
                {
                    Symbol = symbol,
                    Bids = new List<OrderBookLevel>(),
                    Asks = new List<OrderBookLevel>(),
                    UpdatedAt = DateTime.UtcNow
                };
            }

            var orderBook = new OrderBookDto
            {
                Symbol = symbol,
                Bids = ParseOrderBookLevels(orderBookData.BidsJson).Take(depth).ToList(),
                Asks = ParseOrderBookLevels(orderBookData.AsksJson).Take(depth).ToList(),
                UpdatedAt = orderBookData.UpdatedAt
            };

            _logger.LogInformation("Retrieved order book for {Symbol} with depth {Depth}", symbol, depth);
            return orderBook;
        }, "Failed to retrieve order book data");
    }

    private static List<OrderBookLevel> ParseOrderBookLevels(string json)
    {
        try
        {
            if (string.IsNullOrEmpty(json))
                return new List<OrderBookLevel>();

            var levels = System.Text.Json.JsonSerializer.Deserialize<decimal[][]>(json);
            return levels?.Select(level => new OrderBookLevel
            {
                Price = level[0],
                Size = level[1]
            }).ToList() ?? new List<OrderBookLevel>();
        }
        catch
        {
            return new List<OrderBookLevel>();
        }
    }
}