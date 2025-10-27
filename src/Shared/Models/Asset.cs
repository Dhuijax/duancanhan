using System.ComponentModel.DataAnnotations;

namespace OKX.Cosmos.Shared.Models;

public class Asset
{
    public int AssetId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Symbol { get; set; } = string.Empty;
    
    [MaxLength(200)]
    public string? Name { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<Market> BaseMarkets { get; set; } = new List<Market>();
    public virtual ICollection<Market> QuoteMarkets { get; set; } = new List<Market>();
}