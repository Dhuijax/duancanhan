using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Shared.Services;

public interface IPortfolioService
{
    Task<IEnumerable<PortfolioDto>> GetUserPortfoliosAsync(int userId);
    Task<PortfolioDto?> GetPortfolioAsync(int portfolioId, int userId);
    Task<PortfolioDto> CreatePortfolioAsync(int userId, CreatePortfolioRequest request);
    Task<PortfolioDto> UpdatePortfolioAsync(int portfolioId, int userId, UpdatePortfolioRequest request);
    Task DeletePortfolioAsync(int portfolioId, int userId);
    Task<PortfolioTransactionDto> AddTransactionAsync(int portfolioId, int userId, CreateTransactionRequest request);
    Task<PortfolioTransactionDto> UpdateTransactionAsync(int transactionId, int userId, UpdateTransactionRequest request);
    Task DeleteTransactionAsync(int transactionId, int userId);
    Task<IEnumerable<PortfolioTransactionDto>> GetPortfolioTransactionsAsync(int portfolioId, int userId, int page = 1, int pageSize = 50);
    Task<PortfolioSummaryDto> GetPortfolioSummaryAsync(int portfolioId, int userId);
    Task RecalculatePortfolioValuesAsync(int portfolioId);
    Task RecalculateAllPortfolioValuesAsync();
}

public class PortfolioDto
{
    public int PortfolioId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public decimal TotalValue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalPnL { get; set; }
    public decimal TotalPnLPercentage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? LastCalculatedAt { get; set; }
}

public class PortfolioTransactionDto
{
    public int TransactionId { get; set; }
    public int PortfolioId { get; set; }
    public int MarketId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Fee { get; set; }
    public decimal TotalValue { get; set; }
    public string? Notes { get; set; }
    public DateTime TransactionDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public MarketDto? Market { get; set; }
}

public class PortfolioSummaryDto
{
    public int PortfolioId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal TotalValue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalPnL { get; set; }
    public decimal TotalPnLPercentage { get; set; }
    public DateTime? LastCalculatedAt { get; set; }
    public List<PortfolioHoldingDto> Holdings { get; set; } = new();
}

public class PortfolioHoldingDto
{
    public int MarketId { get; set; }
    public decimal Quantity { get; set; }
    public decimal AveragePrice { get; set; }
    public decimal CurrentPrice { get; set; }
    public decimal TotalCost { get; set; }
    public decimal CurrentValue { get; set; }
    public decimal PnL { get; set; }
    public decimal PnLPercentage { get; set; }
    public MarketDto? Market { get; set; }
}

public class CreatePortfolioRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdatePortfolioRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateTransactionRequest
{
    public int MarketId { get; set; }
    public TransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Fee { get; set; } = 0;
    public string? Notes { get; set; }
    public DateTime? TransactionDate { get; set; }
}

public class UpdateTransactionRequest
{
    public TransactionType Type { get; set; }
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Fee { get; set; } = 0;
    public string? Notes { get; set; }
    public DateTime? TransactionDate { get; set; }
}