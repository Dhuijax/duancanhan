using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OKX.Cosmos.Shared.Configuration;
using OKX.Cosmos.Shared.Data;

namespace OKX.Cosmos.Api.Services;

/// <summary>
/// Background service to cleanup expired refresh tokens
/// </summary>
public class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RefreshTokenCleanupService> _logger;
    private readonly JwtSettings _jwtSettings;

    public RefreshTokenCleanupService(
        IServiceProvider serviceProvider,
        ILogger<RefreshTokenCleanupService> logger,
        IOptions<JwtSettings> jwtSettings)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _jwtSettings = jwtSettings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_jwtSettings.AutoCleanupExpiredTokens)
        {
            _logger.LogInformation("Refresh token cleanup is disabled");
            return;
        }

        _logger.LogInformation("Refresh token cleanup service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredTokensAsync();
                await Task.Delay(TimeSpan.FromHours(_jwtSettings.CleanupIntervalHours), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Refresh token cleanup service is stopping");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during refresh token cleanup");
                // Wait a shorter time before retrying on error
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }
    }

    private async Task CleanupExpiredTokensAsync()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CosmosDbContext>();

        try
        {
            var cutoffDate = DateTime.UtcNow;
            
            // Find expired or revoked tokens
            var expiredTokens = await context.RefreshTokens
                .Where(rt => rt.ExpiresAt < cutoffDate || rt.IsRevoked)
                .ToListAsync();

            if (expiredTokens.Any())
            {
                _logger.LogInformation("Cleaning up {Count} expired/revoked refresh tokens", expiredTokens.Count);
                
                context.RefreshTokens.RemoveRange(expiredTokens);
                await context.SaveChangesAsync();
                
                _logger.LogInformation("Successfully cleaned up {Count} refresh tokens", expiredTokens.Count);
            }
            else
            {
                _logger.LogDebug("No expired refresh tokens found for cleanup");
            }

            // Cleanup excess tokens per user (keep only the most recent ones)
            await CleanupExcessTokensPerUserAsync(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup expired refresh tokens");
            throw;
        }
    }

    private async Task CleanupExcessTokensPerUserAsync(CosmosDbContext context)
    {
        try
        {
            // Get users with more than the maximum allowed refresh tokens
            var usersWithExcessTokens = await context.RefreshTokens
                .Where(rt => !rt.IsRevoked && rt.ExpiresAt > DateTime.UtcNow)
                .GroupBy(rt => rt.UserId)
                .Where(g => g.Count() > _jwtSettings.MaxRefreshTokensPerUser)
                .Select(g => new { UserId = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var userGroup in usersWithExcessTokens)
            {
                // Keep only the most recent tokens for each user
                var tokensToRemove = await context.RefreshTokens
                    .Where(rt => rt.UserId == userGroup.UserId && !rt.IsRevoked && rt.ExpiresAt > DateTime.UtcNow)
                    .OrderByDescending(rt => rt.CreatedAt)
                    .Skip(_jwtSettings.MaxRefreshTokensPerUser)
                    .ToListAsync();

                if (tokensToRemove.Any())
                {
                    _logger.LogInformation("Removing {Count} excess refresh tokens for user {UserId}", 
                        tokensToRemove.Count, userGroup.UserId);
                    
                    context.RefreshTokens.RemoveRange(tokensToRemove);
                }
            }

            if (usersWithExcessTokens.Any())
            {
                await context.SaveChangesAsync();
                _logger.LogInformation("Cleaned up excess refresh tokens for {UserCount} users", 
                    usersWithExcessTokens.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to cleanup excess refresh tokens per user");
            throw;
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Refresh token cleanup service is stopping");
        await base.StopAsync(stoppingToken);
    }
}