using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Services;

public class AlertService : IAlertService
{
    private readonly CosmosDbContext _context;
    private readonly ILogger<AlertService> _logger;

    public AlertService(CosmosDbContext context, ILogger<AlertService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<PriceAlertDto>> GetUserAlertsAsync(int userId, AlertStatus? status = null)
    {
        var query = _context.PriceAlerts
            .Where(a => a.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        var alerts = await query
            .Include(a => a.Market)
                .ThenInclude(m => m.MarketStats)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();

        return alerts.Select(MapToDto);
    }

    public async Task<PriceAlertDto?> GetAlertAsync(int alertId, int userId)
    {
        var alert = await _context.PriceAlerts
            .Where(a => a.AlertId == alertId && a.UserId == userId)
            .Include(a => a.Market)
                .ThenInclude(m => m.MarketStats)
            .FirstOrDefaultAsync();

        return alert != null ? MapToDto(alert) : null;
    }

    public async Task<PriceAlertDto> CreateAlertAsync(int userId, CreateAlertRequest request)
    {
        // Validate that the market exists
        var marketExists = await _context.Markets
            .AnyAsync(m => m.MarketId == request.MarketId);

        if (!marketExists)
        {
            throw new InvalidOperationException("Market not found");
        }

        var alert = new PriceAlert
        {
            UserId = userId,
            MarketId = request.MarketId,
            Condition = request.Condition,
            TargetPrice = request.TargetPrice,
            PercentageChange = request.PercentageChange,
            Message = BuildAlertMessage(request.Message, request.Condition, request.TargetPrice, request.PercentageChange),
            Status = AlertStatus.Active,
            IsRepeating = request.IsRepeating,
            ExpiresAt = request.ExpiresAt,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.PriceAlerts.Add(alert);
        await _context.SaveChangesAsync();

        // Load the market data
        await _context.Entry(alert)
            .Reference(a => a.Market)
            .LoadAsync();

        _logger.LogInformation("Created alert {AlertId} for user {UserId} on market {MarketId}", 
            alert.AlertId, userId, request.MarketId);

        return MapToDto(alert);
    }

    public async Task<PriceAlertDto> UpdateAlertAsync(int alertId, int userId, UpdateAlertRequest request)
    {
        var alert = await _context.PriceAlerts
            .Where(a => a.AlertId == alertId && a.UserId == userId)
            .Include(a => a.Market)
                .ThenInclude(m => m.MarketStats)
            .FirstOrDefaultAsync();

        if (alert == null)
        {
            throw new InvalidOperationException("Alert not found");
        }

        alert.Condition = request.Condition;
        alert.TargetPrice = request.TargetPrice;
        alert.PercentageChange = request.PercentageChange;
        alert.Message = BuildAlertMessage(request.Message, request.Condition, request.TargetPrice, request.PercentageChange);
        alert.Status = request.Status;
        alert.IsRepeating = request.IsRepeating;
        alert.ExpiresAt = request.ExpiresAt;
        alert.UpdatedAt = DateTime.UtcNow;

        // If reactivating a triggered alert, reset trigger data
        if (alert.Status == AlertStatus.Active && alert.TriggeredAt.HasValue)
        {
            alert.TriggeredAt = null;
            alert.TriggeredPrice = null;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated alert {AlertId} for user {UserId}", alertId, userId);

        return MapToDto(alert);
    }

    public async Task DeleteAlertAsync(int alertId, int userId)
    {
        var alert = await _context.PriceAlerts
            .Where(a => a.AlertId == alertId && a.UserId == userId)
            .FirstOrDefaultAsync();

        if (alert == null)
        {
            throw new InvalidOperationException("Alert not found");
        }

        _context.PriceAlerts.Remove(alert);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted alert {AlertId} for user {UserId}", alertId, userId);
    }

    public async Task<bool> TriggerAlertAsync(int alertId, decimal triggeredPrice)
    {
        var alert = await _context.PriceAlerts
            .Where(a => a.AlertId == alertId && a.Status == AlertStatus.Active)
            .FirstOrDefaultAsync();

        if (alert == null)
        {
            return false;
        }

        alert.Status = AlertStatus.Triggered;
        alert.TriggeredAt = DateTime.UtcNow;
        alert.TriggeredPrice = triggeredPrice;
        alert.UpdatedAt = DateTime.UtcNow;

        // If it's a repeating alert, create a new one
        if (alert.IsRepeating)
        {
            var newAlert = new PriceAlert
            {
                UserId = alert.UserId,
                MarketId = alert.MarketId,
                Condition = alert.Condition,
                TargetPrice = alert.TargetPrice,
                PercentageChange = alert.PercentageChange,
                Message = alert.Message,
                Status = AlertStatus.Active,
                IsRepeating = alert.IsRepeating,
                ExpiresAt = alert.ExpiresAt,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.PriceAlerts.Add(newAlert);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Triggered alert {AlertId} at price {Price}", alertId, triggeredPrice);

        return true;
    }

    public async Task<IEnumerable<PriceAlertDto>> GetTriggeredAlertsAsync(int userId)
    {
        var alerts = await _context.PriceAlerts
            .Where(a => a.UserId == userId && a.Status == AlertStatus.Triggered)
            .Include(a => a.Market)
                .ThenInclude(m => m.MarketStats)
            .OrderByDescending(a => a.TriggeredAt)
            .ToListAsync();

        return alerts.Select(MapToDto);
    }

    public async Task MarkAlertAsReadAsync(int alertId, int userId)
    {
        var alert = await _context.PriceAlerts
            .Where(a => a.AlertId == alertId && a.UserId == userId && a.Status == AlertStatus.Triggered)
            .FirstOrDefaultAsync();

        if (alert == null)
        {
            throw new InvalidOperationException("Alert not found or not triggered");
        }

        alert.Status = AlertStatus.Read;
        alert.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Marked alert {AlertId} as read for user {UserId}", alertId, userId);
    }

    public async Task ScanAndTriggerAlertsAsync()
    {
        var activeAlerts = await _context.PriceAlerts
            .Where(a => a.Status == AlertStatus.Active)
            .Where(a => !a.ExpiresAt.HasValue || a.ExpiresAt > DateTime.UtcNow)
            .Include(a => a.Market)
                .ThenInclude(m => m.MarketStats)
            .ToListAsync();

        var triggeredCount = 0;

        foreach (var alert in activeAlerts)
        {
            if (alert.Market?.MarketStats?.LastPrice == null) continue;

            var currentPrice = alert.Market.MarketStats.LastPrice.Value;
            var shouldTrigger = false;

            switch (alert.Condition)
            {
                case AlertCondition.Above:
                    shouldTrigger = currentPrice >= alert.TargetPrice;
                    break;
                case AlertCondition.Below:
                    shouldTrigger = currentPrice <= alert.TargetPrice;
                    break;
                case AlertCondition.PriceChange:
                    var change24h = alert.Market.MarketStats?.Change24h;
                    if (change24h.HasValue)
                    {
                        shouldTrigger = Math.Abs(change24h.Value) >= Math.Abs(alert.TargetPrice);
                    }
                    break;
                case AlertCondition.PercentageChange:
                    if (alert.PercentageChange.HasValue)
                    {
                        var change = alert.Market.MarketStats?.Change24h;
                        var lastPrice = alert.Market.MarketStats?.LastPrice;
                        if (change.HasValue && lastPrice.HasValue)
                        {
                            var previousPrice = lastPrice.Value - change.Value;
                            if (previousPrice != 0)
                            {
                                var changePercent = Math.Abs(change.Value / previousPrice * 100);
                                shouldTrigger = changePercent >= Math.Abs(alert.PercentageChange.Value);
                            }
                        }
                    }
                    break;
            }

            if (shouldTrigger)
            {
                await TriggerAlertAsync(alert.AlertId, currentPrice);
                triggeredCount++;
            }
        }

        if (triggeredCount > 0)
        {
            _logger.LogInformation("Triggered {Count} alerts during scan", triggeredCount);
        }
    }

    public async Task<int> GetActiveAlertCountAsync(int userId)
    {
        return await _context.PriceAlerts
            .CountAsync(a => a.UserId == userId && a.Status == AlertStatus.Active);
    }

    private static PriceAlertDto MapToDto(PriceAlert alert)
    {
        return new PriceAlertDto
        {
            AlertId = alert.AlertId,
            UserId = alert.UserId,
            MarketId = alert.MarketId,
            Condition = alert.Condition,
            TargetPrice = alert.TargetPrice,
            PercentageChange = alert.PercentageChange,
            Message = alert.Message,
            Status = alert.Status,
            IsRepeating = alert.IsRepeating,
            ExpiresAt = alert.ExpiresAt,
            TriggeredAt = alert.TriggeredAt,
            TriggeredPrice = alert.TriggeredPrice,
            CreatedAt = alert.CreatedAt,
            UpdatedAt = alert.UpdatedAt,
            Market = alert.Market != null ? new MarketDto
            {
                MarketId = alert.Market.MarketId,
                Symbol = alert.Market.Symbol,
                BaseCurrency = alert.Market.BaseAsset,
                QuoteCurrency = alert.Market.QuoteAsset,
                LastPrice = alert.Market.MarketStats?.LastPrice,
                PriceChange24h = alert.Market.MarketStats?.PriceChange24h,
                PriceChangePercent24h = alert.Market.MarketStats?.PriceChange24h != null && alert.Market.MarketStats?.LastPrice != null && alert.Market.MarketStats.LastPrice != 0 
                    ? (alert.Market.MarketStats.PriceChange24h / (alert.Market.MarketStats.LastPrice - alert.Market.MarketStats.PriceChange24h)) * 100 
                    : null,
                Volume24h = alert.Market.MarketStats?.Volume24h,
                IsActive = alert.Market.Status == "active"
            } : null
        };
    }

    private static string BuildAlertMessage(string? rawMessage, AlertCondition condition, decimal targetPrice, decimal? percentageChange)
    {
        var message = rawMessage?.Trim();
        if (!string.IsNullOrWhiteSpace(message)) return message!;

        // Provide a sensible default message when none is supplied
        return condition switch
        {
            AlertCondition.Above => $"Price above {targetPrice}",
            AlertCondition.Below => $"Price below {targetPrice}",
            AlertCondition.PriceChange => $"Price change target {targetPrice}",
            AlertCondition.PercentageChange => percentageChange.HasValue
                ? $"Price moves {percentageChange.Value}%"
                : "Price percentage change",
            _ => "Price alert"
        };
    }
}
