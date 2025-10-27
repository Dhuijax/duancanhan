using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class AlertController : BaseApiController
{
    private readonly IAlertService _alertService;
    private readonly ILogger<AlertController> _logger;

    public AlertController(IAlertService alertService, ILogger<AlertController> logger)
    {
        _alertService = alertService;
        _logger = logger;
    }

    /// <summary>
    /// Get all alerts for the current user
    /// </summary>
    /// <returns>List of user's price alerts</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<PriceAlertDto>>>> GetAlerts()
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var alerts = await _alertService.GetUserAlertsAsync(userId.Value);
            _logger.LogInformation("Retrieved {Count} alerts for user {UserId}", alerts.Count(), userId.Value);
            return alerts;
        }, "Failed to retrieve alerts");
    }

    /// <summary>
    /// Get a specific alert by ID
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <returns>Price alert details</returns>
    [HttpGet("{alertId}")]
    public async Task<ActionResult<ApiResponse<PriceAlertDto>>> GetAlert(int alertId)
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var alert = await _alertService.GetAlertAsync(alertId, userId.Value);
            
            if (alert == null)
            {
                _logger.LogWarning("Alert {AlertId} not found for user {UserId}", alertId, userId.Value);
                throw new KeyNotFoundException("Alert not found");
            }

            _logger.LogInformation("Retrieved alert {AlertId} for user {UserId}", alertId, userId.Value);
            return alert;
        }, "Failed to retrieve alert");
    }

    /// <summary>
    /// Create a new price alert
    /// </summary>
    /// <param name="request">Alert creation request</param>
    /// <returns>Created alert details</returns>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<PriceAlertDto>>> CreateAlert([FromBody] CreateAlertRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<PriceAlertDto>();
        }

        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var alert = await _alertService.CreateAlertAsync(userId.Value, request);
            
            _logger.LogInformation("Created alert {AlertId} for user {UserId}", alert.AlertId, userId.Value);
            return alert;
        }, "Failed to create alert");
    }

    /// <summary>
    /// Update an existing price alert
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <param name="request">Alert update request</param>
    /// <returns>Updated alert details</returns>
    [HttpPut("{alertId}")]
    public async Task<ActionResult<ApiResponse<PriceAlertDto>>> UpdateAlert(int alertId, [FromBody] UpdateAlertRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<PriceAlertDto>();
        }

        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var alert = await _alertService.UpdateAlertAsync(alertId, userId.Value, request);
            
            if (alert == null)
            {
                _logger.LogWarning("Alert {AlertId} not found for user {UserId}", alertId, userId.Value);
                throw new KeyNotFoundException("Alert not found");
            }

            _logger.LogInformation("Updated alert {AlertId} for user {UserId}", alertId, userId.Value);
            return alert;
        }, "Failed to update alert");
    }

    /// <summary>
    /// Delete a price alert
    /// </summary>
    /// <param name="alertId">Alert ID</param>
    /// <returns>No content on success</returns>
    [HttpDelete("{alertId}")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteAlert(int alertId)
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            await _alertService.DeleteAlertAsync(alertId, userId.Value);
            
            _logger.LogInformation("Deleted alert {AlertId} for user {UserId}", alertId, userId.Value);
            return true; // Return success indicator
        }, "Failed to delete alert");
    }

    /// <summary>
    /// Manually trigger an alert for testing purposes
    /// </summary>
    /// <param name="alertId">Alert ID to trigger</param>
    /// <param name="request">Trigger alert request</param>
    /// <returns>No content on success</returns>
    [HttpPost("{alertId}/trigger")]
    public async Task<ActionResult<ApiResponse<bool>>> TriggerAlert(int alertId, [FromBody] TriggerAlertRequest request)
    {
        if (!ModelState.IsValid)
        {
            return ValidationError<bool>();
        }

        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            var success = await _alertService.TriggerAlertAsync(alertId, request.TriggeredPrice);
            
            _logger.LogInformation("Triggered alert {AlertId} for user {UserId} at price {Price}", 
                alertId, userId.Value, request.TriggeredPrice);
            return success;
        }, "Failed to trigger alert");
    }

    [HttpPost("{alertId}/mark-read")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkAlertAsRead(int alertId)
    {
        return await ExecuteAsync(async () =>
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                throw new UnauthorizedAccessException("User not found");
            }
            
            // Verify user owns the alert
            var alert = await _alertService.GetAlertAsync(alertId, userId.Value);
            if (alert == null)
            {
                throw new KeyNotFoundException("Alert not found");
            }

            await _alertService.MarkAlertAsReadAsync(alertId, userId.Value);
            _logger.LogInformation("Marked alert {AlertId} as read for user {UserId}", alertId, userId.Value);
            return true;
        }, "Failed to mark alert as read");
    }

    /// <summary>
    /// Scan and trigger alerts based on current market prices
    /// </summary>
    /// <returns>No content on success</returns>
    [HttpPost("scan")]
    public async Task<ActionResult<ApiResponse<bool>>> ScanAndTriggerAlerts()
    {
        return await ExecuteAsync(async () =>
        {
            await _alertService.ScanAndTriggerAlertsAsync();
            _logger.LogInformation("Alert scanning completed");
            return true; // Return success indicator
        }, "Failed to scan and trigger alerts");
    }
}