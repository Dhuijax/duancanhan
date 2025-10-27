using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeedController : ControllerBase
{
    private readonly CosmosDbContext _context;
    private readonly ILogger<SeedController> _logger;

    public SeedController(CosmosDbContext context, ILogger<SeedController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpPost("sample-data")]
    public async Task<IActionResult> SeedSampleData()
    {
        try
        {
            // Check if data already exists
            if (await _context.Assets.AnyAsync())
            {
                return Ok(new { message = "Sample data already exists" });
            }

            // Insert assets
            var assets = new[]
            {
                new Asset { Symbol = "BTC", Name = "Bitcoin" },
                new Asset { Symbol = "ETH", Name = "Ethereum" },
                new Asset { Symbol = "USDT", Name = "Tether" },
                new Asset { Symbol = "BNB", Name = "Binance Coin" },
                new Asset { Symbol = "ADA", Name = "Cardano" },
                new Asset { Symbol = "SOL", Name = "Solana" }
            };

            _context.Assets.AddRange(assets);
            await _context.SaveChangesAsync();

            // Insert markets
            var markets = new[]
            {
                new Market { BaseAsset = "BTC", QuoteAsset = "USDT", Symbol = "BTC-USDT", Status = "active" },
                new Market { BaseAsset = "ETH", QuoteAsset = "USDT", Symbol = "ETH-USDT", Status = "active" },
                new Market { BaseAsset = "BNB", QuoteAsset = "USDT", Symbol = "BNB-USDT", Status = "active" },
                new Market { BaseAsset = "ADA", QuoteAsset = "USDT", Symbol = "ADA-USDT", Status = "active" },
                new Market { BaseAsset = "SOL", QuoteAsset = "USDT", Symbol = "SOL-USDT", Status = "active" }
            };

            _context.Markets.AddRange(markets);
            await _context.SaveChangesAsync();

            // Insert market stats
            var random = new Random();
            var marketStats = new[]
            {
                new MarketStats 
                { 
                    MarketId = markets[0].MarketId, 
                    LastPrice = 45000.00m, 
                    Change24h = 2.5m, 
                    High24h = 46000.00m, 
                    Low24h = 44000.00m, 
                    Volume24h = 1500000000.00m, 
                    UpdatedAt = DateTime.UtcNow 
                },
                new MarketStats 
                { 
                    MarketId = markets[1].MarketId, 
                    LastPrice = 2800.00m, 
                    Change24h = 3.2m, 
                    High24h = 2850.00m, 
                    Low24h = 2750.00m, 
                    Volume24h = 800000000.00m, 
                    UpdatedAt = DateTime.UtcNow 
                },
                new MarketStats 
                { 
                    MarketId = markets[2].MarketId, 
                    LastPrice = 320.00m, 
                    Change24h = -1.5m, 
                    High24h = 325.00m, 
                    Low24h = 315.00m, 
                    Volume24h = 150000000.00m, 
                    UpdatedAt = DateTime.UtcNow 
                },
                new MarketStats 
                { 
                    MarketId = markets[3].MarketId, 
                    LastPrice = 0.45m, 
                    Change24h = 5.8m, 
                    High24h = 0.48m, 
                    Low24h = 0.43m, 
                    Volume24h = 50000000.00m, 
                    UpdatedAt = DateTime.UtcNow 
                },
                new MarketStats 
                { 
                    MarketId = markets[4].MarketId, 
                    LastPrice = 95.00m, 
                    Change24h = 4.2m, 
                    High24h = 98.00m, 
                    Low24h = 92.00m, 
                    Volume24h = 200000000.00m, 
                    UpdatedAt = DateTime.UtcNow 
                }
            };

            _context.MarketStats.AddRange(marketStats);
            await _context.SaveChangesAsync();

            // Insert sample candle data for BTC-USDT (last 24 hours)
            var btcMarket = markets[0];
            var startTime = DateTime.UtcNow.AddHours(-24);
            var candles1h = new List<Candle1h>();

            for (int i = 0; i < 24; i++)
            {
                var timestamp = startTime.AddHours(i);
                var basePrice = 44800 + (random.NextDouble() * 400);
                
                candles1h.Add(new Candle1h
                {
                    MarketId = btcMarket.MarketId,
                    Ts = timestamp,
                    Open = (decimal)(basePrice + (random.NextDouble() * 100 - 50)),
                    High = (decimal)(basePrice + (random.NextDouble() * 200)),
                    Low = (decimal)(basePrice - (random.NextDouble() * 200)),
                    Close = (decimal)(basePrice + (random.NextDouble() * 100 - 50)),
                    Volume = (decimal)(1000000 + (random.NextDouble() * 500000)),
                    TradesCount = random.Next(300, 800)
                });
            }

            _context.Candles1h.AddRange(candles1h);

            // Insert sample trades for BTC-USDT
            var trades = new List<Trade>();
            for (int i = 0; i < 50; i++)
            {
                trades.Add(new Trade
                {
                    MarketId = btcMarket.MarketId,
                    TradeId = $"trade_{DateTime.UtcNow.Ticks}_{i}",
                    Price = (decimal)(44800 + (random.NextDouble() * 400)),
                    Qty = (decimal)(random.NextDouble() * 10),
                    Side = random.Next(2) == 0 ? "buy" : "sell",
                    Ts = DateTime.UtcNow.AddMinutes(-i)
                });
            }

            _context.Trades.AddRange(trades);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Sample data seeded successfully");
            return Ok(new { message = "Sample data seeded successfully", marketsCount = markets.Length, candlesCount = candles1h.Count, tradesCount = trades.Count });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error seeding sample data");
            return StatusCode(500, new { message = "Error seeding sample data", error = ex.Message });
        }
    }

    [HttpDelete("clear-data")]
    public async Task<IActionResult> ClearData()
    {
        try
        {
            // Clear all data in reverse order of dependencies
            _context.Trades.RemoveRange(_context.Trades);
            _context.Candles1h.RemoveRange(_context.Candles1h);
            _context.Candles5m.RemoveRange(_context.Candles5m);
            _context.Candles1m.RemoveRange(_context.Candles1m);
            _context.MarketStats.RemoveRange(_context.MarketStats);
            _context.Markets.RemoveRange(_context.Markets);
            _context.Assets.RemoveRange(_context.Assets);

            await _context.SaveChangesAsync();

            _logger.LogInformation("All data cleared successfully");
            return Ok(new { message = "All data cleared successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing data");
            return StatusCode(500, new { message = "Error clearing data", error = ex.Message });
        }
    }
}