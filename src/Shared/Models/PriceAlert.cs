using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public enum AlertCondition
{
    Above = 1,
    Below = 2,
    PriceChange = 3,
    PercentageChange = 4
}

public enum AlertStatus
{
    Active = 1,
    Triggered = 2,
    Disabled = 3,
    Expired = 4,
    Read = 5
}

public class PriceAlert
{
    public int AlertId { get; set; }
    
    [Required]
    public int UserId { get; set; }
    
    [Required]
    public int MarketId { get; set; }
    
    [Required]
    public AlertCondition Condition { get; set; }
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal TargetPrice { get; set; }
    
    [Column(TypeName = "decimal(8,4)")]
    public decimal? PercentageChange { get; set; }
    
    [Required]
    [StringLength(200)]
    public string Message { get; set; } = string.Empty;
    
    public AlertStatus Status { get; set; } = AlertStatus.Active;
    
    public bool IsRepeating { get; set; } = false;
    
    public DateTime? ExpiresAt { get; set; }
    
    public DateTime? TriggeredAt { get; set; }
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal? TriggeredPrice { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Market Market { get; set; } = null!;
}