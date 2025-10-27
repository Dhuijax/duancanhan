using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Services;

public class PortfolioService : IPortfolioService
{
    private readonly CosmosDbContext _context;
    private readonly ILogger<PortfolioService> _logger;

    public PortfolioService(CosmosDbContext context, ILogger<PortfolioService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<PortfolioDto>> GetUserPortfoliosAsync(int userId)
    {
        var portfolios = await _context.Portfolios
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.IsDefault)
            .ThenBy(p => p.CreatedAt)
            .ToListAsync();

        return portfolios.Select(MapToDto);
    }

    public async Task<PortfolioDto?> GetPortfolioAsync(int portfolioId, int userId)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        return portfolio != null ? MapToDto(portfolio) : null;
    }

    public async Task<PortfolioDto> CreatePortfolioAsync(int userId, CreatePortfolioRequest request)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Portfolio name is required", nameof(request));
        }

        var duplicateExists = await _context.Portfolios
            .AnyAsync(p => p.UserId == userId && p.Name == name);

        if (duplicateExists)
        {
            throw new ArgumentException("A portfolio with this name already exists", nameof(request));
        }

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description!.Trim();

        var portfolio = new Portfolio
        {
            UserId = userId,
            Name = name,
            Description = description,
            IsDefault = false,
            TotalValue = 0,
            TotalCost = 0,
            TotalPnL = 0,
            TotalPnLPercentage = 0,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Portfolios.Add(portfolio);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created portfolio {PortfolioId} for user {UserId}", portfolio.PortfolioId, userId);

        return MapToDto(portfolio);
    }

    public async Task<PortfolioDto> UpdatePortfolioAsync(int portfolioId, int userId, UpdatePortfolioRequest request)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        if (portfolio == null)
        {
            throw new InvalidOperationException("Portfolio not found");
        }

        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Portfolio name is required", nameof(request));
        }

        var duplicateExists = await _context.Portfolios
            .AnyAsync(p => p.UserId == userId && p.PortfolioId != portfolioId && p.Name == name);

        if (duplicateExists)
        {
            throw new ArgumentException("A portfolio with this name already exists", nameof(request));
        }

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description!.Trim();

        portfolio.Name = name;
        portfolio.Description = description;
        portfolio.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated portfolio {PortfolioId} for user {UserId}", portfolioId, userId);

        return MapToDto(portfolio);
    }

    public async Task DeletePortfolioAsync(int portfolioId, int userId)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        if (portfolio == null)
        {
            throw new InvalidOperationException("Portfolio not found");
        }

        if (portfolio.IsDefault)
        {
            throw new InvalidOperationException("Cannot delete default portfolio");
        }

        _context.Portfolios.Remove(portfolio);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted portfolio {PortfolioId} for user {UserId}", portfolioId, userId);
    }

    public async Task<PortfolioTransactionDto> AddTransactionAsync(int portfolioId, int userId, CreateTransactionRequest request)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        if (portfolio == null)
        {
            throw new InvalidOperationException("Portfolio not found");
        }

        var totalValue = request.Quantity * request.Price;
        if (request.Type == TransactionType.Sell)
        {
            totalValue = -totalValue; // Negative for sells
        }

        var transaction = new PortfolioTransaction
        {
            PortfolioId = portfolioId,
            MarketId = request.MarketId,
            Type = request.Type,
            Quantity = request.Quantity,
            Price = request.Price,
            Fee = request.Fee,
            TotalValue = totalValue - request.Fee,
            Notes = request.Notes,
            TransactionDate = request.TransactionDate ?? DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        _context.PortfolioTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        // Recalculate portfolio values
        await RecalculatePortfolioValuesAsync(portfolioId);

        // Load the market data
        await _context.Entry(transaction)
            .Reference(t => t.Market)
            .LoadAsync();

        _logger.LogInformation("Added transaction {TransactionId} to portfolio {PortfolioId} for user {UserId}", 
            transaction.TransactionId, portfolioId, userId);

        return MapToTransactionDto(transaction);
    }

    public async Task<PortfolioTransactionDto> UpdateTransactionAsync(int transactionId, int userId, UpdateTransactionRequest request)
    {
        var transaction = await _context.PortfolioTransactions
            .Include(t => t.Portfolio)
            .Where(t => t.TransactionId == transactionId && t.Portfolio.UserId == userId)
            .FirstOrDefaultAsync();

        if (transaction == null)
        {
            throw new InvalidOperationException("Transaction not found");
        }

        var totalValue = request.Quantity * request.Price;
        if (request.Type == TransactionType.Sell)
        {
            totalValue = -totalValue;
        }

        transaction.Type = request.Type;
        transaction.Quantity = request.Quantity;
        transaction.Price = request.Price;
        transaction.Fee = request.Fee;
        transaction.TotalValue = totalValue - request.Fee;
        transaction.Notes = request.Notes;
        transaction.TransactionDate = request.TransactionDate ?? transaction.TransactionDate;

        await _context.SaveChangesAsync();

        // Recalculate portfolio values
        await RecalculatePortfolioValuesAsync(transaction.PortfolioId);

        _logger.LogInformation("Updated transaction {TransactionId} for user {UserId}", transactionId, userId);

        return MapToTransactionDto(transaction);
    }

    public async Task DeleteTransactionAsync(int transactionId, int userId)
    {
        var transaction = await _context.PortfolioTransactions
            .Include(t => t.Portfolio)
            .Where(t => t.TransactionId == transactionId && t.Portfolio.UserId == userId)
            .FirstOrDefaultAsync();

        if (transaction == null)
        {
            throw new InvalidOperationException("Transaction not found");
        }

        var portfolioId = transaction.PortfolioId;
        _context.PortfolioTransactions.Remove(transaction);
        await _context.SaveChangesAsync();

        // Recalculate portfolio values
        await RecalculatePortfolioValuesAsync(portfolioId);

        _logger.LogInformation("Deleted transaction {TransactionId} for user {UserId}", transactionId, userId);
    }

    public async Task<IEnumerable<PortfolioTransactionDto>> GetPortfolioTransactionsAsync(int portfolioId, int userId, int page = 1, int pageSize = 50)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        if (portfolio == null)
        {
            throw new InvalidOperationException("Portfolio not found");
        }

        var transactions = await _context.PortfolioTransactions
            .Where(t => t.PortfolioId == portfolioId)
            .Include(t => t.Market)
                .ThenInclude(m => m.MarketStats)
            .OrderByDescending(t => t.TransactionDate)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return transactions.Select(MapToTransactionDto);
    }

    public async Task<PortfolioSummaryDto> GetPortfolioSummaryAsync(int portfolioId, int userId)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId && p.UserId == userId)
            .FirstOrDefaultAsync();

        if (portfolio == null)
        {
            throw new InvalidOperationException("Portfolio not found");
        }

        // Calculate holdings
        var holdings = await CalculateHoldingsAsync(portfolioId);

        return new PortfolioSummaryDto
        {
            PortfolioId = portfolio.PortfolioId,
            Name = portfolio.Name,
            TotalValue = portfolio.TotalValue,
            TotalCost = portfolio.TotalCost,
            TotalPnL = portfolio.TotalPnL,
            TotalPnLPercentage = portfolio.TotalPnLPercentage,
            LastCalculatedAt = portfolio.LastCalculatedAt,
            Holdings = holdings.ToList()
        };
    }

    public async Task RecalculatePortfolioValuesAsync(int portfolioId)
    {
        var portfolio = await _context.Portfolios
            .Where(p => p.PortfolioId == portfolioId)
            .FirstOrDefaultAsync();

        if (portfolio == null) return;

        var holdings = await CalculateHoldingsAsync(portfolioId);
        
        portfolio.TotalCost = holdings.Sum(h => h.TotalCost);
        portfolio.TotalValue = holdings.Sum(h => h.CurrentValue);
        portfolio.TotalPnL = portfolio.TotalValue - portfolio.TotalCost;
        portfolio.TotalPnLPercentage = portfolio.TotalCost > 0 ? (portfolio.TotalPnL / portfolio.TotalCost) * 100 : 0;
        portfolio.LastCalculatedAt = DateTime.UtcNow;
        portfolio.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Recalculated values for portfolio {PortfolioId}", portfolioId);
    }

    public async Task RecalculateAllPortfolioValuesAsync()
    {
        var portfolioIds = await _context.Portfolios
            .Select(p => p.PortfolioId)
            .ToListAsync();

        foreach (var portfolioId in portfolioIds)
        {
            await RecalculatePortfolioValuesAsync(portfolioId);
        }

        _logger.LogInformation("Recalculated values for all portfolios");
    }

    private async Task<IEnumerable<PortfolioHoldingDto>> CalculateHoldingsAsync(int portfolioId)
    {
        var transactions = await _context.PortfolioTransactions
            .Where(t => t.PortfolioId == portfolioId)
            .Include(t => t.Market)
                .ThenInclude(m => m.MarketStats)
            .ToListAsync();

        var holdings = new Dictionary<int, PortfolioHoldingDto>();

        foreach (var transaction in transactions)
        {
            if (!holdings.ContainsKey(transaction.MarketId))
            {
                holdings[transaction.MarketId] = new PortfolioHoldingDto
                {
                    MarketId = transaction.MarketId,
                    Quantity = 0,
                    TotalCost = 0,
                    Market = transaction.Market != null ? new MarketDto
                    {
                        MarketId = transaction.Market.MarketId,
                        Symbol = transaction.Market.Symbol,
                        BaseCurrency = transaction.Market.BaseAsset,
                        QuoteCurrency = transaction.Market.QuoteAsset,
                        LastPrice = transaction.Market.MarketStats?.LastPrice,
                        PriceChange24h = transaction.Market.MarketStats?.PriceChange24h,
                        PriceChangePercent24h = transaction.Market.MarketStats?.PriceChange24h != null && transaction.Market.MarketStats?.LastPrice != null && transaction.Market.MarketStats.LastPrice != 0 
                            ? (transaction.Market.MarketStats.PriceChange24h / (transaction.Market.MarketStats.LastPrice - transaction.Market.MarketStats.PriceChange24h)) * 100 
                            : null,
                        Volume24h = transaction.Market.MarketStats?.Volume24h,
                        IsActive = transaction.Market.Status == "active"
                    } : null
                };
            }

            var holding = holdings[transaction.MarketId];

            switch (transaction.Type)
            {
                case TransactionType.Buy:
                    holding.Quantity += transaction.Quantity;
                    holding.TotalCost += transaction.Quantity * transaction.Price + transaction.Fee;
                    break;
                case TransactionType.Sell:
                    holding.Quantity -= transaction.Quantity;
                    holding.TotalCost -= transaction.Quantity * transaction.Price - transaction.Fee;
                    break;
                case TransactionType.Fee:
                    holding.TotalCost += transaction.Fee;
                    break;
            }
        }

        // Calculate current values and PnL
        foreach (var holding in holdings.Values)
        {
            if (holding.Quantity > 0)
            {
                holding.AveragePrice = holding.TotalCost / holding.Quantity;
                holding.CurrentPrice = holding.Market?.LastPrice ?? 0;
                holding.CurrentValue = holding.Quantity * holding.CurrentPrice;
                holding.PnL = holding.CurrentValue - holding.TotalCost;
                holding.PnLPercentage = holding.TotalCost > 0 ? (holding.PnL / holding.TotalCost) * 100 : 0;
            }
        }

        return holdings.Values.Where(h => h.Quantity > 0);
    }

    private static PortfolioDto MapToDto(Portfolio portfolio)
    {
        return new PortfolioDto
        {
            PortfolioId = portfolio.PortfolioId,
            Name = portfolio.Name,
            Description = portfolio.Description,
            IsDefault = portfolio.IsDefault,
            TotalValue = portfolio.TotalValue,
            TotalCost = portfolio.TotalCost,
            TotalPnL = portfolio.TotalPnL,
            TotalPnLPercentage = portfolio.TotalPnLPercentage,
            CreatedAt = portfolio.CreatedAt,
            UpdatedAt = portfolio.UpdatedAt,
            LastCalculatedAt = portfolio.LastCalculatedAt
        };
    }

    private static PortfolioTransactionDto MapToTransactionDto(PortfolioTransaction transaction)
    {
        return new PortfolioTransactionDto
        {
            TransactionId = transaction.TransactionId,
            PortfolioId = transaction.PortfolioId,
            MarketId = transaction.MarketId,
            Type = transaction.Type,
            Quantity = transaction.Quantity,
            Price = transaction.Price,
            Fee = transaction.Fee,
            TotalValue = transaction.TotalValue,
            Notes = transaction.Notes,
            TransactionDate = transaction.TransactionDate,
            CreatedAt = transaction.CreatedAt,
            Market = transaction.Market != null ? new MarketDto
            {
                MarketId = transaction.Market.MarketId,
            Symbol = transaction.Market.Symbol,
            BaseCurrency = transaction.Market.BaseAsset,
            QuoteCurrency = transaction.Market.QuoteAsset,
            LastPrice = transaction.Market.MarketStats?.LastPrice,
            PriceChange24h = transaction.Market.MarketStats?.PriceChange24h,
            PriceChangePercent24h = transaction.Market.MarketStats?.PriceChange24h != null && transaction.Market.MarketStats?.LastPrice != null && transaction.Market.MarketStats.LastPrice != 0 
                ? (transaction.Market.MarketStats.PriceChange24h / (transaction.Market.MarketStats.LastPrice - transaction.Market.MarketStats.PriceChange24h)) * 100 
                : null,
            Volume24h = transaction.Market.MarketStats?.Volume24h,
            IsActive = transaction.Market.Status == "active"
            } : null
        };
    }
}

