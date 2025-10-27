using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.DTOs;

namespace OKX.Cosmos.Shared.Data;

public class CosmosDbContext : DbContext
{
    private readonly IConfiguration? _configuration;
    
    public CosmosDbContext(DbContextOptions<CosmosDbContext> options) : base(options)
    {
    }
    
    public CosmosDbContext(DbContextOptions<CosmosDbContext> options, IConfiguration configuration) 
        : base(options)
    {
        _configuration = configuration;
    }

    public DbSet<Asset> Assets { get; set; }
    public DbSet<Market> Markets { get; set; }
    public DbSet<Candle1m> Candles1m { get; set; }
    public DbSet<Candle5m> Candles5m { get; set; }
    public DbSet<Candle1h> Candles1h { get; set; }
    public DbSet<Trade> Trades { get; set; }
    public DbSet<OrderBook> OrderBooks { get; set; }
    public DbSet<OrderBookSnapshot> OrderBookSnapshots { get; set; }
    public DbSet<OrderBookDelta> OrderBookDeltas { get; set; }
    public DbSet<MarketStats> MarketStats { get; set; }
    
    // P0 Feature entities
    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<Watchlist> Watchlists { get; set; }
    public DbSet<WatchlistItem> WatchlistItems { get; set; }
    public DbSet<Portfolio> Portfolios { get; set; }
    public DbSet<PortfolioTransaction> PortfolioTransactions { get; set; }
    public DbSet<PriceAlert> PriceAlerts { get; set; }
    public DbSet<ApiKey> ApiKeys { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured && _configuration != null)
        {
            var provider = _configuration["Database:Provider"]?.ToLower() ?? "sqlite";
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            
            switch (provider)
            {
                case "sqlite":
                    optionsBuilder.UseSqlite(connectionString);
                    break;
                case "sqlserver":
                    optionsBuilder.UseSqlServer(connectionString);
                    break;
                case "postgresql":
                    optionsBuilder.UseNpgsql(connectionString);
                    break;
                default:
                    optionsBuilder.UseSqlite(connectionString);
                    break;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Asset configuration
        modelBuilder.Entity<Asset>(entity =>
        {
            entity.HasKey(e => e.AssetId);
            entity.HasIndex(e => e.Symbol).IsUnique();
            entity.Property(e => e.AssetId).ValueGeneratedOnAdd();
        });

        // Market configuration
        modelBuilder.Entity<Market>(entity =>
        {
            entity.HasKey(e => e.MarketId);
            entity.HasIndex(e => e.Symbol).IsUnique();
            entity.Property(e => e.MarketId).ValueGeneratedOnAdd();
            
            // Relationships with Assets
            entity.HasOne<Asset>()
                .WithMany(a => a.BaseMarkets)
                .HasForeignKey(m => m.BaseAsset)
                .HasPrincipalKey(a => a.Symbol)
                .OnDelete(DeleteBehavior.Restrict);
                
            entity.HasOne<Asset>()
                .WithMany(a => a.QuoteMarkets)
                .HasForeignKey(m => m.QuoteAsset)
                .HasPrincipalKey(a => a.Symbol)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Candle configurations
        modelBuilder.Entity<Candle1m>(entity =>
        {
            entity.ToTable("Candles1m");
            entity.HasKey(e => new { e.MarketId, e.Ts });
            entity.HasIndex(e => e.Ts);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.Candles1m)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<Candle5m>(entity =>
        {
            entity.ToTable("Candles5m");
            entity.HasKey(e => new { e.MarketId, e.Ts });
            entity.HasIndex(e => e.Ts);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.Candles5m)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<Candle1h>(entity =>
        {
            entity.ToTable("Candles1h");
            entity.HasKey(e => new { e.MarketId, e.Ts });
            entity.HasIndex(e => e.Ts);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.Candles1h)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Trade configuration
        modelBuilder.Entity<Trade>(entity =>
        {
            entity.HasKey(e => new { e.MarketId, e.TradeId });
            entity.HasIndex(e => e.Ts);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.Trades)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // OrderBook configuration
        modelBuilder.Entity<OrderBook>(entity =>
        {
            entity.HasKey(e => e.Symbol);
            entity.HasIndex(e => e.UpdatedAt);
            
            // Ignore navigation properties that are computed from JSON
            entity.Ignore(e => e.Bids);
            entity.Ignore(e => e.Asks);
            entity.Ignore(e => e.Spread);
        });
        
        // Ignore OrderBookLevel as it's a DTO, not an entity
        modelBuilder.Ignore<OrderBookLevel>();

        // OrderBook configurations
        modelBuilder.Entity<OrderBookSnapshot>(entity =>
        {
            entity.HasKey(e => new { e.MarketId, e.Ts, e.Level });
            entity.HasIndex(e => e.Ts);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.OrderBookSnapshots)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderBookDelta>(entity =>
        {
            entity.HasKey(e => new { e.MarketId, e.Ts });
            entity.HasIndex(e => e.Sequence);
            
            entity.HasOne(e => e.Market)
                .WithMany(m => m.OrderBookDeltas)
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // MarketStats configuration
        modelBuilder.Entity<MarketStats>(entity =>
        {
            entity.HasKey(e => e.MarketId);
            entity.HasIndex(e => e.UpdatedAt);
            
            entity.HasOne(e => e.Market)
                .WithOne(m => m.MarketStats)
                .HasForeignKey<MarketStats>(e => e.MarketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // P0 Feature configurations
        ConfigureUserEntities(modelBuilder);
    }

    private static void ConfigureUserEntities(ModelBuilder modelBuilder)
    {
        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.UserId).ValueGeneratedOnAdd();
        });

        // RefreshToken configuration
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.RefreshTokenId);
            entity.HasIndex(e => e.Token).IsUnique();
            entity.HasIndex(e => e.ExpiresAt);
            entity.Property(e => e.RefreshTokenId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Watchlist configuration
        modelBuilder.Entity<Watchlist>(entity =>
        {
            entity.HasKey(e => e.WatchlistId);
            entity.HasIndex(e => new { e.UserId, e.Name }).IsUnique();
            entity.Property(e => e.WatchlistId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.Watchlists)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // WatchlistItem configuration
        modelBuilder.Entity<WatchlistItem>(entity =>
        {
            entity.HasKey(e => e.WatchlistItemId);
            entity.HasIndex(e => new { e.WatchlistId, e.MarketId }).IsUnique();
            entity.Property(e => e.WatchlistItemId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.Watchlist)
                .WithMany(w => w.WatchlistItems)
                .HasForeignKey(e => e.WatchlistId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Market)
                .WithMany()
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Portfolio configuration
        modelBuilder.Entity<Portfolio>(entity =>
        {
            entity.HasKey(e => e.PortfolioId);
            entity.HasIndex(e => new { e.UserId, e.Name }).IsUnique();
            entity.Property(e => e.PortfolioId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.Portfolios)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // PortfolioTransaction configuration
        modelBuilder.Entity<PortfolioTransaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId);
            entity.HasIndex(e => e.TransactionDate);
            entity.HasIndex(e => new { e.PortfolioId, e.MarketId });
            entity.Property(e => e.TransactionId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.Portfolio)
                .WithMany(p => p.Transactions)
                .HasForeignKey(e => e.PortfolioId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Market)
                .WithMany()
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // PriceAlert configuration
        modelBuilder.Entity<PriceAlert>(entity =>
        {
            entity.HasKey(e => e.AlertId);
            entity.HasIndex(e => new { e.UserId, e.MarketId, e.Status });
            entity.HasIndex(e => e.Status);
            entity.Property(e => e.AlertId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.PriceAlerts)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasOne(e => e.Market)
                .WithMany()
                .HasForeignKey(e => e.MarketId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ApiKey configuration
        modelBuilder.Entity<ApiKey>(entity =>
        {
            entity.HasKey(e => e.ApiKeyId);
            entity.HasIndex(e => e.KeyHash).IsUnique();
            entity.HasIndex(e => e.KeyPrefix);
            entity.Property(e => e.ApiKeyId).ValueGeneratedOnAdd();
            
            entity.HasOne(e => e.User)
                .WithMany(u => u.ApiKeys)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}