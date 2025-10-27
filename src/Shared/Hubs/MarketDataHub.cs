using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace OKX.Cosmos.Shared.Hubs;

[Authorize]
public class MarketDataHub : Hub
{
    public async Task JoinMarketGroup(string marketSymbol)
    {
        if (string.IsNullOrWhiteSpace(marketSymbol))
        {
            throw new HubException("Invalid market symbol");
        }
        
        await Groups.AddToGroupAsync(Context.ConnectionId, $"market_{marketSymbol}");
    }

    public async Task LeaveMarketGroup(string marketSymbol)
    {
        if (string.IsNullOrWhiteSpace(marketSymbol))
        {
            throw new HubException("Invalid market symbol");
        }
        
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"market_{marketSymbol}");
    }

    public async Task JoinAllMarketsGroup()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "all_markets");
    }

    public async Task LeaveAllMarketsGroup()
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, "all_markets");
    }

    public async Task JoinUserGroup()
    {
        var userId = GetCurrentUserId();
        if (userId.HasValue)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId.Value}");
        }
    }

    public async Task LeaveUserGroup()
    {
        var userId = GetCurrentUserId();
        if (userId.HasValue)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId.Value}");
        }
    }

    public override async Task OnConnectedAsync()
    {
        // Automatically join user group when connected
        var userId = GetCurrentUserId();
        if (userId.HasValue)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId.Value}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Clean up any group memberships if needed
        var userId = GetCurrentUserId();
        if (userId.HasValue)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId.Value}");
        }
        await base.OnDisconnectedAsync(exception);
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = Context.User?.FindFirst("userId")?.Value ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out var userId))
        {
            return null;
        }
        return userId;
    }
}