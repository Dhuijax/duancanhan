using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public class MarketStats
{
    [Key]
    public int MarketId { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? LastPrice { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Change24h { get; set; }
    
    // Alias for compatibility
    public decimal? PriceChange24h => Change24h;
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? High24h { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Low24h { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Volume24h { get; set; }
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation property
    public virtual Market Market { get; set; } = null!;
}