using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Shared.Services;

public interface IAlertService
{
    Task<IEnumerable<PriceAlertDto>> GetUserAlertsAsync(int userId, AlertStatus? status = null);
    Task<PriceAlertDto?> GetAlertAsync(int alertId, int userId);
    Task<PriceAlertDto> CreateAlertAsync(int userId, CreateAlertRequest request);
    Task<PriceAlertDto> UpdateAlertAsync(int alertId, int userId, UpdateAlertRequest request);
    Task DeleteAlertAsync(int alertId, int userId);
    Task<bool> TriggerAlertAsync(int alertId, decimal triggeredPrice);
    Task<IEnumerable<PriceAlertDto>> GetTriggeredAlertsAsync(int userId);
    Task MarkAlertAsReadAsync(int alertId, int userId);
    Task ScanAndTriggerAlertsAsync();
    Task<int> GetActiveAlertCountAsync(int userId);
}

public class PriceAlertDto
{
    public int AlertId { get; set; }
    public int UserId { get; set; }
    public int MarketId { get; set; }
    public AlertCondition Condition { get; set; }
    public decimal TargetPrice { get; set; }
    public decimal? PercentageChange { get; set; }
    public string? Message { get; set; }
    public AlertStatus Status { get; set; }
    public bool IsRepeating { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? TriggeredAt { get; set; }
    public decimal? TriggeredPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public MarketDto? Market { get; set; }
}

public class CreateAlertRequest
{
    public int MarketId { get; set; }
    public AlertCondition Condition { get; set; }
    public decimal TargetPrice { get; set; }
    public decimal? PercentageChange { get; set; }
    public string? Message { get; set; }
    public bool IsRepeating { get; set; } = false;
    public DateTime? ExpiresAt { get; set; }
}

public class UpdateAlertRequest
{
    public AlertCondition Condition { get; set; }
    public decimal TargetPrice { get; set; }
    public decimal? PercentageChange { get; set; }
    public string? Message { get; set; }
    public bool IsRepeating { get; set; } = false;
    public DateTime? ExpiresAt { get; set; }
    public AlertStatus Status { get; set; }
}

public class TriggerAlertRequest
{
    public decimal TriggeredPrice { get; set; }
}