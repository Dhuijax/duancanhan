using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public class Portfolio
{
    public int PortfolioId { get; set; }
    
    [Required]
    public int UserId { get; set; }
    
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Description { get; set; }
    
    public bool IsDefault { get; set; } = false;
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal TotalValue { get; set; } = 0;
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal TotalCost { get; set; } = 0;
    
    [Column(TypeName = "decimal(18,8)")]
    public decimal TotalPnL { get; set; } = 0;
    
    [Column(TypeName = "decimal(8,4)")]
    public decimal TotalPnLPercentage { get; set; } = 0;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? LastCalculatedAt { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual ICollection<PortfolioTransaction> Transactions { get; set; } = new List<PortfolioTransaction>();
}