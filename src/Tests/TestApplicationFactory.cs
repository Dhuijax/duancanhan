using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Tests;

public class TestApplicationFactory<TProgram> : WebApplicationFactory<TProgram> where TProgram : class
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Clear existing configuration sources
            config.Sources.Clear();
            
            // Override configuration for testing
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:AutoMigrate"] = "false",
                ["Database:Provider"] = "InMemory",
                ["Database:ConnectionString"] = "TestDatabase",
                ["Database:EnableSensitiveDataLogging"] = "true",
                ["Database:EnableDetailedErrors"] = "true",
                ["ConnectionStrings:DefaultConnection"] = "TestDatabase",

                // JWT settings required for authentication in integration tests
                ["JwtSettings:SecretKey"] = "OKX_COSMOS_TEST_SECRET_KEY_MUST_BE_AT_LEAST_32_CHARS_LONG__",
                ["JwtSettings:Issuer"] = "OKX.Cosmos.Api",
                ["JwtSettings:Audience"] = "OKX.Cosmos.Client",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "15",
                ["JwtSettings:RefreshTokenExpirationDays"] = "7",
                ["JwtSettings:ClockSkewSeconds"] = "0",
                ["JwtSettings:ValidateLifetime"] = "true",
                ["JwtSettings:ValidateIssuer"] = "true",
                ["JwtSettings:ValidateAudience"] = "true",
                ["JwtSettings:ValidateIssuerSigningKey"] = "true",
                ["JwtSettings:RequireHttpsMetadata"] = "false",
                ["JwtSettings:SaveToken"] = "false",
                ["JwtSettings:IncludeErrorDetails"] = "true",
                ["JwtSettings:MaxRefreshTokensPerUser"] = "5",
                ["JwtSettings:AutoCleanupExpiredTokens"] = "true",
                ["JwtSettings:CleanupIntervalHours"] = "24"
            });
        });

        builder.ConfigureServices(services =>
        {
            // Remove ALL existing DbContext and DbContextOptions registrations
            var descriptorsToRemove = services.Where(d => 
                d.ServiceType == typeof(DbContextOptions<CosmosDbContext>) ||
                d.ServiceType == typeof(CosmosDbContext) ||
                d.ServiceType == typeof(DbContextOptions) ||
                (d.ServiceType.IsGenericType && d.ServiceType.GetGenericTypeDefinition() == typeof(DbContextOptions<>)) ||
                d.ImplementationType?.Name.Contains("DbContext") == true ||
                d.ServiceType.Name.Contains("DbContext")
            ).ToList();

            foreach (var descriptor in descriptorsToRemove)
            {
                services.Remove(descriptor);
            }

            // Clear any existing database provider registrations
            var providerDescriptors = services.Where(d => 
                d.ServiceType.FullName?.Contains("EntityFramework") == true ||
                d.ImplementationType?.FullName?.Contains("EntityFramework") == true
            ).ToList();

            foreach (var descriptor in providerDescriptors)
            {
                services.Remove(descriptor);
            }

            // Add in-memory database with fresh registration
            services.AddDbContext<CosmosDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDatabase");
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }, ServiceLifetime.Scoped);

            // Build the service provider
            var serviceProvider = services.BuildServiceProvider();

            // Create a scope to obtain a reference to the database context
            using var scope = serviceProvider.CreateScope();
            var scopedServices = scope.ServiceProvider;
            var db = scopedServices.GetRequiredService<CosmosDbContext>();
            var logger = scopedServices.GetRequiredService<ILogger<TestApplicationFactory<TProgram>>>();

            try
            {
                Console.WriteLine("Ensuring database is created...");
                // Ensure the database is created
                db.Database.EnsureCreated();
                Console.WriteLine("Database created successfully");

                // Seed the database with test data
                Console.WriteLine("About to call SeedTestData...");
                SeedTestData(db);
                Console.WriteLine("SeedTestData completed");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error seeding database: {ex.Message}");
                logger.LogError(ex, "An error occurred seeding the test database");
            }
        });

        builder.UseEnvironment("Testing");
    }

    private static void SeedTestData(CosmosDbContext context)
    {
        Console.WriteLine("SeedTestData called");
        
        // Check if data already exists to avoid duplicate seeding
        var existingMarkets = context.Markets.Count();
        Console.WriteLine($"Existing markets count: {existingMarkets}");
        
        if (context.Markets.Any())
        {
            Console.WriteLine("Data already seeded, skipping");
            return; // Data already seeded
        }
        
        Console.WriteLine("Starting to seed test data...");

        // Seed a baseline user that doesn't conflict with integration test usernames
        var testUser = new OKX.Cosmos.Shared.Models.User
        {
            Username = "seeduser",
            Email = "seed@example.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("SeedPassword123!"),
            FirstName = "Seed",
            LastName = "User",
            IsEmailVerified = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        context.Users.Add(testUser);
        context.SaveChanges(); // Save user first to get ID

        // Seed test markets
        var btcMarket = new OKX.Cosmos.Shared.Models.Market
        {
            Symbol = "BTC-USDT",
            BaseAsset = "BTC",
            QuoteAsset = "USDT",
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        var ethMarket = new OKX.Cosmos.Shared.Models.Market
        {
            Symbol = "ETH-USDT",
            BaseAsset = "ETH",
            QuoteAsset = "USDT",
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        context.Markets.AddRange(btcMarket, ethMarket);
        context.SaveChanges(); // Save markets to get IDs

        // Get the saved markets with their generated IDs
        var savedBtcMarket = context.Markets.First(m => m.Symbol == "BTC-USDT");
        var savedEthMarket = context.Markets.First(m => m.Symbol == "ETH-USDT");

        // Seed test market stats
        var btcStats = new OKX.Cosmos.Shared.Models.MarketStats
        {
            MarketId = savedBtcMarket.MarketId,
            LastPrice = 45000.00m,
            Volume24h = 1000000.00m,
            Change24h = 2.5m,
            High24h = 46000.00m,
            Low24h = 44000.00m,
            UpdatedAt = DateTime.UtcNow
        };

        var ethStats = new OKX.Cosmos.Shared.Models.MarketStats
        {
            MarketId = savedEthMarket.MarketId,
            LastPrice = 3000.00m,
            Volume24h = 500000.00m,
            Change24h = 1.8m,
            High24h = 3100.00m,
            Low24h = 2950.00m,
            UpdatedAt = DateTime.UtcNow
        };

        context.MarketStats.AddRange(btcStats, ethStats);
        context.SaveChanges();

        // Seed test trades data
        var trades = new List<OKX.Cosmos.Shared.Models.Trade>();
        var random = new Random();
        var baseTime = DateTime.UtcNow.AddHours(-2);

        // Generate some BTC trades
        for (int i = 0; i < 10; i++)
        {
            trades.Add(new OKX.Cosmos.Shared.Models.Trade
            {
                TradeId = $"btc_trade_{i}",
                Symbol = "BTC-USDT",
                Price = 45000m + (decimal)(random.NextDouble() * 1000 - 500), // 44500-45500
                Qty = (decimal)(random.NextDouble() * 0.1), // 0-0.1 BTC
                Side = random.Next(2) == 0 ? "buy" : "sell",
                Ts = baseTime.AddMinutes(i * 5)
            });
        }

        // Generate some ETH trades
        for (int i = 0; i < 10; i++)
        {
            trades.Add(new OKX.Cosmos.Shared.Models.Trade
            {
                TradeId = $"eth_trade_{i}",
                Symbol = "ETH-USDT",
                Price = 3000m + (decimal)(random.NextDouble() * 100 - 50), // 2950-3050
                Qty = (decimal)(random.NextDouble() * 1), // 0-1 ETH
                Side = random.Next(2) == 0 ? "buy" : "sell",
                Ts = baseTime.AddMinutes(i * 5)
            });
        }

        context.Trades.AddRange(trades);
        context.SaveChanges();

        // Verify data was seeded
        var marketCount = context.Markets.Count();
        var statsCount = context.MarketStats.Count();
        var tradesCount = context.Trades.Count();
        Console.WriteLine($"Seeded {marketCount} markets, {statsCount} market stats, and {tradesCount} trades");
    }
}