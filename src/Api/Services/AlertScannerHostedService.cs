using Microsoft.AspNetCore.SignalR;
using OKX.Cosmos.Shared.Hubs;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Services;

public class AlertScannerHostedService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AlertScannerHostedService> _logger;
    private readonly IHubContext<MarketDataHub> _hubContext;
    private readonly TimeSpan _scanInterval = TimeSpan.FromSeconds(15);

    public AlertScannerHostedService(
        IServiceProvider serviceProvider,
        ILogger<AlertScannerHostedService> logger,
        IHubContext<MarketDataHub> hubContext)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _hubContext = hubContext;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Alert Scanner Hosted Service started");
        
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ScanAndTriggerAlertsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running alert scan cycle");
            }

            try
            {
                await Task.Delay(_scanInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation("Alert Scanner Hosted Service stopped");
    }

    private async Task ScanAndTriggerAlertsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var alertService = scope.ServiceProvider.GetRequiredService<IAlertService>();

        try
        {
            // Get all active alerts and check if they should be triggered
            await alertService.ScanAndTriggerAlertsAsync();

            // Get triggered alerts to send notifications
            var triggeredAlerts = await GetRecentlyTriggeredAlertsAsync(alertService);

            foreach (var alert in triggeredAlerts)
            {
                await SendAlertNotificationAsync(alert, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during alert scanning and triggering");
        }
    }

    private Task<IEnumerable<dynamic>> GetRecentlyTriggeredAlertsAsync(IAlertService alertService)
    {
        // This is a simplified approach - in a real implementation, you might want to track
        // which alerts were just triggered in this scan cycle
        // For now, we'll return an empty list since the AlertService.ScanAndTriggerAlertsAsync
        // already handles the triggering logic
        return Task.FromResult<IEnumerable<dynamic>>(new List<dynamic>());
    }

    private async Task SendAlertNotificationAsync(dynamic alert, CancellationToken cancellationToken)
    {
        try
        {
            var notification = new
            {
                AlertId = alert.AlertId,
                Symbol = alert.Symbol,
                Condition = alert.Condition,
                TargetPrice = alert.TargetPrice,
                TriggeredPrice = alert.TriggeredPrice,
                Message = alert.Message,
                TriggeredAt = alert.TriggeredAt,
                Type = "PriceAlertTriggered"
            };

            // Send to user-specific group
            await _hubContext.Clients.Group($"user_{alert.UserId}")
                .SendAsync("PriceAlertTriggered", notification, cancellationToken);

            _logger.LogInformation("Sent alert notification for alert {AlertId} to user {UserId}", 
                (object)alert.AlertId, (object)alert.UserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending alert notification for alert {AlertId}", (object)alert.AlertId);
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Alert Scanner Hosted Service is stopping");
        await base.StopAsync(stoppingToken);
    }
}