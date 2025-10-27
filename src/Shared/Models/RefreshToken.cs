using System.ComponentModel.DataAnnotations;

namespace OKX.Cosmos.Shared.Models;

public class RefreshToken
{
    public int RefreshTokenId { get; set; }
    
    [Required]
    public int UserId { get; set; }
    
    [Required]
    [StringLength(255)]
    public string Token { get; set; } = string.Empty;
    
    public DateTime ExpiresAt { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public bool IsRevoked { get; set; } = false;
    
    public DateTime? RevokedAt { get; set; }
    
    [StringLength(255)]
    public string? ReplacedByToken { get; set; }
    
    // Navigation properties
    public virtual User User { get; set; } = null!;
    
    // Helper properties
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsActive => !IsRevoked && !IsExpired;
}