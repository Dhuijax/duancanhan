using System.ComponentModel.DataAnnotations;

namespace OKX.Cosmos.Shared.Models;

public class Market
{
    public int MarketId { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Exchange { get; set; } = "OKX";
    
    [Required]
    [MaxLength(50)]
    public string BaseAsset { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(50)]
    public string QuoteAsset { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(100)]
    public string Symbol { get; set; } = string.Empty;
    
    [MaxLength(50)]
    public string? Status { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<Candle1m> Candles1m { get; set; } = new List<Candle1m>();
    public virtual ICollection<Candle5m> Candles5m { get; set; } = new List<Candle5m>();
    public virtual ICollection<Candle1h> Candles1h { get; set; } = new List<Candle1h>();
    public virtual ICollection<Trade> Trades { get; set; } = new List<Trade>();
    public virtual ICollection<OrderBookSnapshot> OrderBookSnapshots { get; set; } = new List<OrderBookSnapshot>();
    public virtual ICollection<OrderBookDelta> OrderBookDeltas { get; set; } = new List<OrderBookDelta>();
    public virtual MarketStats? MarketStats { get; set; }
}