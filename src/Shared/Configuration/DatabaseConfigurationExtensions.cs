using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OKX.Cosmos.Shared.Data;

namespace OKX.Cosmos.Shared.Configuration;

public static class DatabaseConfigurationExtensions
{
    /// <summary>
    /// Configure Entity Framework with dynamic database provider
    /// </summary>
    public static IServiceCollection AddCosmosDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var databaseSettings = configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>() ?? new DatabaseSettings();
        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));

        var connectionString = GetConnectionString(configuration, databaseSettings.Provider);
        
        services.AddDbContext<CosmosDbContext>(options =>
        {
            ConfigureDbContextOptions(options, databaseSettings, connectionString);
        });

        return services;
    }

    /// <summary>
    /// Configure DbContext options based on provider and settings
    /// </summary>
    private static void ConfigureDbContextOptions(DbContextOptionsBuilder options, DatabaseSettings settings, string connectionString)
    {
        switch (settings.Provider.ToLower())
        {
            case "sqlite":
                options.UseSqlite(connectionString, sqliteOptions =>
                {
                    sqliteOptions.MigrationsAssembly(settings.MigrationsAssembly);
                    sqliteOptions.CommandTimeout(settings.CommandTimeout);
                });
                break;

            case "sqlserver":
                options.UseSqlServer(connectionString, sqlServerOptions =>
                {
                    sqlServerOptions.MigrationsAssembly(settings.MigrationsAssembly);
                    sqlServerOptions.CommandTimeout(settings.CommandTimeout);
                    sqlServerOptions.EnableRetryOnFailure(
                        maxRetryCount: settings.MaxRetryCount,
                        maxRetryDelay: TimeSpan.FromSeconds(settings.MaxRetryDelay),
                        errorNumbersToAdd: null);
                });
                break;

            case "postgresql":
                options.UseNpgsql(connectionString, npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(settings.MigrationsAssembly);
                    npgsqlOptions.CommandTimeout(settings.CommandTimeout);
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: settings.MaxRetryCount,
                        maxRetryDelay: TimeSpan.FromSeconds(settings.MaxRetryDelay),
                        errorCodesToAdd: null);
                });
                break;

            case "inmemory":
                options.UseInMemoryDatabase(connectionString);
                break;

            default:
                throw new InvalidOperationException($"Unsupported database provider: {settings.Provider}");
        }

        // Configure common options
        if (settings.EnableSensitiveDataLogging)
        {
            options.EnableSensitiveDataLogging();
        }

        if (settings.EnableDetailedErrors)
        {
            options.EnableDetailedErrors();
        }

        // Configure logging
        options.LogTo(Console.WriteLine, LogLevel.Information);
    }

    /// <summary>
    /// Get connection string based on provider and environment
    /// </summary>
    private static string GetConnectionString(IConfiguration configuration, string provider)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        
        return provider.ToLower() switch
        {
            "sqlite" => GetSqliteConnectionString(configuration, environment),
            "sqlserver" => GetSqlServerConnectionString(configuration, environment),
            "postgresql" => GetPostgreSqlConnectionString(configuration, environment),
            "inmemory" => "TestDatabase",
            _ => throw new InvalidOperationException($"Unsupported database provider: {provider}")
        };
    }

    private static string GetSqliteConnectionString(IConfiguration configuration, string environment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        
        if (string.IsNullOrEmpty(connectionString))
        {
            // Default SQLite connection string
            var dbPath = environment == "Development" 
                ? "okx-cosmos-dev.db" 
                : "okx-cosmos.db";
            connectionString = $"Data Source={dbPath}";
        }

        return connectionString;
    }

    private static string GetSqlServerConnectionString(IConfiguration configuration, string environment)
    {
        var connectionString = environment == "Production"
            ? configuration.GetConnectionString("ProductionConnection")
            : configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("SQL Server connection string not found in configuration");
        }

        return connectionString;
    }

    private static string GetPostgreSqlConnectionString(IConfiguration configuration, string environment)
    {
        var connectionString = environment == "Production"
            ? configuration.GetConnectionString("PostgreSQLConnection")
            : configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("PostgreSQL connection string not found in configuration");
        }

        return connectionString;
    }

    /// <summary>
    /// Apply database migrations if auto-migrate is enabled
    /// </summary>
    public static async Task<IServiceProvider> ApplyDatabaseMigrationsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var databaseSettings = configuration.GetSection(DatabaseSettings.SectionName).Get<DatabaseSettings>() ?? new DatabaseSettings();

        if (databaseSettings.AutoMigrate && !databaseSettings.Provider.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<CosmosDbContext>>();

            try
            {
                logger.LogInformation("Applying database migrations...");
                await context.Database.MigrateAsync();
                logger.LogInformation("Database migrations applied successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to apply database migrations");
                throw;
            }
        }

        return serviceProvider;
    }
}