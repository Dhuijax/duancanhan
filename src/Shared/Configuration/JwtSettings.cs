namespace OKX.Cosmos.Shared.Configuration;

public class JwtSettings
{
    public const string SectionName = "JwtSettings";
    
    /// <summary>
    /// Secret key for signing JWT tokens (minimum 32 characters)
    /// </summary>
    public string SecretKey { get; set; } = string.Empty;
    
    /// <summary>
    /// JWT token issuer
    /// </summary>
    public string Issuer { get; set; } = string.Empty;
    
    /// <summary>
    /// JWT token audience
    /// </summary>
    public string Audience { get; set; } = string.Empty;
    
    /// <summary>
    /// Access token expiration time in minutes
    /// </summary>
    public int AccessTokenExpirationMinutes { get; set; } = 15;
    
    /// <summary>
    /// Refresh token expiration time in days
    /// </summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;
    
    /// <summary>
    /// Clock skew tolerance in seconds
    /// </summary>
    public int ClockSkewSeconds { get; set; } = 0;
    
    /// <summary>
    /// Validate token lifetime
    /// </summary>
    public bool ValidateLifetime { get; set; } = true;
    
    /// <summary>
    /// Validate token issuer
    /// </summary>
    public bool ValidateIssuer { get; set; } = true;
    
    /// <summary>
    /// Validate token audience
    /// </summary>
    public bool ValidateAudience { get; set; } = true;
    
    /// <summary>
    /// Validate issuer signing key
    /// </summary>
    public bool ValidateIssuerSigningKey { get; set; } = true;
    
    /// <summary>
    /// Require HTTPS for JWT tokens
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;
    
    /// <summary>
    /// Save token in authentication properties
    /// </summary>
    public bool SaveToken { get; set; } = false;
    
    /// <summary>
    /// Include error details in challenges
    /// </summary>
    public bool IncludeErrorDetails { get; set; } = false;
    
    /// <summary>
    /// Maximum number of refresh tokens per user
    /// </summary>
    public int MaxRefreshTokensPerUser { get; set; } = 5;
    
    /// <summary>
    /// Automatically cleanup expired refresh tokens
    /// </summary>
    public bool AutoCleanupExpiredTokens { get; set; } = true;
    
    /// <summary>
    /// Cleanup interval in hours
    /// </summary>
    public int CleanupIntervalHours { get; set; } = 24;
}