namespace OKX.Cosmos.Shared.Configuration;

public class DatabaseSettings
{
    public const string SectionName = "Database";
    
    /// <summary>
    /// Database provider: SQLite, SqlServer, PostgreSQL
    /// </summary>
    public string Provider { get; set; } = "SQLite";
    
    /// <summary>
    /// Assembly containing migrations
    /// </summary>
    public string MigrationsAssembly { get; set; } = "OKX.Cosmos.Api";
    
    /// <summary>
    /// Enable sensitive data logging for development
    /// </summary>
    public bool EnableSensitiveDataLogging { get; set; } = false;
    
    /// <summary>
    /// Enable detailed errors for development
    /// </summary>
    public bool EnableDetailedErrors { get; set; } = false;
    
    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int CommandTimeout { get; set; } = 30;
    
    /// <summary>
    /// Maximum retry count for transient failures
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
    
    /// <summary>
    /// Maximum retry delay in seconds
    /// </summary>
    public int MaxRetryDelay { get; set; } = 30;
    
    /// <summary>
    /// Enable automatic migrations on startup
    /// </summary>
    public bool AutoMigrate { get; set; } = false;
    
    /// <summary>
    /// Connection pool settings
    /// </summary>
    public ConnectionPoolSettings ConnectionPool { get; set; } = new();
}

public class ConnectionPoolSettings
{
    /// <summary>
    /// Maximum pool size
    /// </summary>
    public int MaxPoolSize { get; set; } = 100;
    
    /// <summary>
    /// Minimum pool size
    /// </summary>
    public int MinPoolSize { get; set; } = 0;
    
    /// <summary>
    /// Connection lifetime in seconds
    /// </summary>
    public int ConnectionLifetime { get; set; } = 300;
    
    /// <summary>
    /// Connection timeout in seconds
    /// </summary>
    public int ConnectionTimeout { get; set; } = 15;
}