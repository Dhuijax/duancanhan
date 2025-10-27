using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public class Trade
{
    public int MarketId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string TradeId { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(50)]
    public string Symbol { get; set; } = string.Empty;
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal Price { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal Qty { get; set; }
    
    [Required]
    [MaxLength(4)]
    public string Side { get; set; } = string.Empty; // "buy" or "sell"
    
    public DateTime Ts { get; set; }
    
    // Alias for compatibility
    public DateTime Timestamp => Ts;
    
    // Navigation property
    public virtual Market Market { get; set; } = null!;
}