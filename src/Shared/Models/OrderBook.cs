using System.ComponentModel.DataAnnotations;
using OKX.Cosmos.Shared.DTOs;

namespace OKX.Cosmos.Shared.Models;

public class OrderBookSnapshot
{
    public int MarketId { get; set; }
    
    public DateTime Ts { get; set; }
    
    public int Level { get; set; }
    
    [Required]
    public string Bids { get; set; } = string.Empty; // JSON: [[price,size],...]
    
    [Required]
    public string Asks { get; set; } = string.Empty; // JSON: [[price,size],...]
    
    // Navigation property
    public virtual Market Market { get; set; } = null!;
}

public class OrderBook
{
    [Key]
    public string Symbol { get; set; } = string.Empty;
    
    public string BidsJson { get; set; } = string.Empty; // JSON: [[price,size],...]
    
    public string AsksJson { get; set; } = string.Empty; // JSON: [[price,size],...]
    
    public DateTime UpdatedAt { get; set; }
    
    // Helper properties for easy access
    public List<OrderBookLevel> Bids 
    { 
        get => System.Text.Json.JsonSerializer.Deserialize<List<OrderBookLevel>>(BidsJson) ?? new();
        set => BidsJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
    
    public List<OrderBookLevel> Asks 
    { 
        get => System.Text.Json.JsonSerializer.Deserialize<List<OrderBookLevel>>(AsksJson) ?? new();
        set => AsksJson = System.Text.Json.JsonSerializer.Serialize(value);
    }
    
    public decimal Spread
    {
        get
        {
            var bestBid = Bids.FirstOrDefault()?.Price ?? 0;
            var bestAsk = Asks.FirstOrDefault()?.Price ?? 0;
            return bestAsk - bestBid;
        }
    }
}

public class OrderBookDelta
{
    public int MarketId { get; set; }
    
    public DateTime Ts { get; set; }
    
    public string? Bids { get; set; } // JSON changed levels
    
    public string? Asks { get; set; } // JSON changed levels
    
    public long? Sequence { get; set; }
    
    // Navigation property
    public virtual Market Market { get; set; } = null!;
}