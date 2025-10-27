using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Tests.Utilities;

/// <summary>
/// Builder pattern for creating test data objects
/// </summary>
public static class TestDataBuilder
{
    public static class Users
    {
        public static RegisterRequest ValidRegisterRequest() => new()
        {
            Username = "testuser",
            Email = "test@example.com",
            Password = "Test123!",
            FirstName = "Test",
            LastName = "User"
        };

        public static LoginRequest ValidLoginRequest() => new()
        {
            UsernameOrEmail = "testuser",
            Password = "Test123!"
        };

        public static UpdateProfileRequest ValidUpdateProfileRequest() => new()
        {
            FirstName = "Updated",
            LastName = "User",
            Email = "updated@example.com"
        };

        public static ChangePasswordRequest ValidChangePasswordRequest() => new()
        {
            CurrentPassword = "Test123!",
            NewPassword = "NewTest123!"
        };

        public static User ValidUser() => new()
        {
            UserId = 1,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "Test",
            LastName = "User",
            IsEmailVerified = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        public static User CreateTestUser(string suffix)
        {
            return new User
            {
                UserId = int.Parse(suffix),
                Username = $"testuser{suffix}",
                Email = $"test{suffix}@example.com",
                FirstName = $"Test{suffix}",
                LastName = $"User{suffix}",
                IsEmailVerified = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }

    public static class Markets
    {
        public static Market CreateTestMarket(string? symbol = null, string? baseAsset = null, string? quoteAsset = null)
        {
            var sym = symbol ?? "TEST-USDT";
            var parts = sym.Split('-');
            
            return new Market
            {
                MarketId = Random.Shared.Next(1000, 9999),
                Symbol = sym,
                BaseAsset = baseAsset ?? parts[0],
                QuoteAsset = quoteAsset ?? parts[1],
                Status = "active",
                CreatedAt = DateTime.UtcNow
            };
        }

        public static Candle1m ValidCandle() => new()
        {
            MarketId = 1,
            Ts = DateTime.UtcNow.AddMinutes(-5),
            Open = 45000m,
            High = 46000m,
            Low = 44500m,
            Close = 45500m,
            Volume = 1000m,
            TradesCount = 50
        };

        public static MarketStats CreateTestMarketData(string symbol, decimal? price = null)
        {
            var basePrice = price ?? Random.Shared.Next(100, 50000);
            
            return new MarketStats
            {
                MarketId = Random.Shared.Next(1000, 9999),
                LastPrice = basePrice,
                Volume24h = Random.Shared.Next(1000, 100000),
                Change24h = (decimal)(Random.Shared.NextDouble() * 20 - 10), // -10% to +10%
                High24h = basePrice * 1.05m,
                Low24h = basePrice * 0.95m,
                UpdatedAt = DateTime.UtcNow
            };
        }

        public static List<CandleDto> CreateTestCandles(string symbol, int count = 10, string interval = "1h")
        {
            var candles = new List<CandleDto>();
            var basePrice = Random.Shared.Next(100, 50000);
            var startTime = DateTime.UtcNow.AddHours(-count);

            for (int i = 0; i < count; i++)
            {
                var open = basePrice + (decimal)(Random.Shared.NextDouble() * 100 - 50);
                var close = open + (decimal)(Random.Shared.NextDouble() * 20 - 10);
                var high = Math.Max(open, close) + (decimal)(Random.Shared.NextDouble() * 10);
                var low = Math.Min(open, close) - (decimal)(Random.Shared.NextDouble() * 10);

                candles.Add(new CandleDto
                {
                    Symbol = symbol,
                    Ts = startTime.AddHours(i),
                    Open = open,
                    High = high,
                    Low = low,
                    Close = close,
                    Volume = Random.Shared.Next(100, 10000),
                    TradesCount = Random.Shared.Next(10, 100)
                });
            }

            return candles;
        }

        public static List<Trade> CreateTestTrades(string symbol, int count = 10)
        {
            var trades = new List<Trade>();
            var basePrice = Random.Shared.Next(100, 50000);

            for (int i = 0; i < count; i++)
            {
                trades.Add(new Trade
                {
                    MarketId = 1,
                    TradeId = $"trade_{Random.Shared.Next(1000, 9999)}",
                    Symbol = symbol,
                    Price = basePrice + (decimal)(Random.Shared.NextDouble() * 100 - 50),
                    Qty = (decimal)(Random.Shared.NextDouble() * 10),
                    Side = Random.Shared.Next(2) == 0 ? "buy" : "sell",
                    Ts = DateTime.UtcNow.AddMinutes(-i)
                });
            }

            return trades.OrderByDescending(t => t.Timestamp).ToList();
        }
    }

    public static class Alerts
    {
        public static CreateAlertRequest ValidCreateAlert() => new()
        {
            MarketId = 1,
            Condition = AlertCondition.Above,
            TargetPrice = 50000m,
            Message = "BTC reached target price",
            IsRepeating = false,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };

        public static UpdateAlertRequest ValidUpdateAlert() => new()
        {
            Condition = AlertCondition.Below,
            TargetPrice = 45000m,
            Message = "Updated alert message",
            IsRepeating = true,
            Status = AlertStatus.Active
        };

        public static PriceAlert ValidAlert() => new()
        {
            AlertId = 1,
            UserId = 1,
            MarketId = 1,
            Condition = AlertCondition.Above,
            TargetPrice = 50000m,
            Message = "Test alert",
            Status = AlertStatus.Active,
            IsRepeating = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public static class Watchlists
    {
        public static CreateWatchlistRequest ValidCreateWatchlist() => new()
        {
            Name = "My Watchlist",
            Description = "Test watchlist"
        };

        public static UpdateWatchlistRequest ValidUpdateWatchlist() => new()
        {
            Name = "Updated Watchlist",
            Description = "Updated description"
        };

        public static Watchlist ValidWatchlist() => new()
        {
            WatchlistId = 1,
            UserId = 1,
            Name = "Test Watchlist",
            Description = "Test description",
            IsDefault = false,
            SortOrder = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        public static WatchlistItem ValidWatchlistItem() => new()
        {
            WatchlistItemId = 1,
            WatchlistId = 1,
            MarketId = 1,
            SortOrder = 1,
            AddedAt = DateTime.UtcNow
        };
    }

    public static class Portfolios
    {
        public static CreatePortfolioRequest ValidCreatePortfolio() => new()
        {
            Name = "My Portfolio",
            Description = "Test portfolio"
        };

        public static UpdatePortfolioRequest ValidUpdatePortfolio() => new()
        {
            Name = "Updated Portfolio",
            Description = "Updated description"
        };

        public static Portfolio ValidPortfolio() => new()
        {
            PortfolioId = 1,
            UserId = 1,
            Name = "Test Portfolio",
            Description = "Test description",
            IsDefault = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        public static PortfolioHoldingDto ValidHolding() => new()
        {
            MarketId = 1,
            Quantity = 1.5m,
            AveragePrice = 45000m,
            CurrentPrice = 46000m,
            TotalCost = 67500m,
            CurrentValue = 69000m,
            PnL = 1500m,
            PnLPercentage = 2.22m
        };
    }
}