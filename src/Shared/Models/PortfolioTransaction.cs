using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public enum TransactionType
{
    Buy = 1,
    Sell = 2,
    Transfer = 3,
    Dividend = 4,
    Fee = 5
}

public class PortfolioTransaction
{
    public int TransactionId { get; set; }
    
    [Required]
    public int PortfolioId { get; set; }
    
    [Required]
    public int MarketId { get; set; }
    
    [Required]
    public TransactionType Type { get; set; }
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal Quantity { get; set; }
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal Price { get; set; }
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal Fee { get; set; } = 0;
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal TotalValue { get; set; }
    
    [StringLength(500)]
    public string? Notes { get; set; }
    
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual Portfolio Portfolio { get; set; } = null!;
    public virtual Market Market { get; set; } = null!;
}