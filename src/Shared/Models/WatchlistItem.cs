using System.ComponentModel.DataAnnotations;

namespace OKX.Cosmos.Shared.Models;

public class WatchlistItem
{
    public int WatchlistItemId { get; set; }
    
    [Required]
    public int WatchlistId { get; set; }
    
    [Required]
    public int MarketId { get; set; }
    
    public int SortOrder { get; set; } = 0;
    
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual Watchlist Watchlist { get; set; } = null!;
    public virtual Market Market { get; set; } = null!;
}