using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Api.Services;

public class WatchlistService : IWatchlistService
{
    private readonly CosmosDbContext _context;
    private readonly ILogger<WatchlistService> _logger;

    public WatchlistService(CosmosDbContext context, ILogger<WatchlistService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<WatchlistDto>> GetUserWatchlistsAsync(int userId)
    {
        var watchlists = await _context.Watchlists
            .Where(w => w.UserId == userId)
            .Include(w => w.WatchlistItems)
                .ThenInclude(i => i.Market)
                    .ThenInclude(m => m.MarketStats)
            .OrderBy(w => w.SortOrder)
            .ThenBy(w => w.CreatedAt)
            .ToListAsync();

        return watchlists.Select(MapToDto);
    }

    public async Task<WatchlistDto?> GetWatchlistAsync(int watchlistId, int userId)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .Include(w => w.WatchlistItems)
                .ThenInclude(i => i.Market)
                    .ThenInclude(m => m.MarketStats)
            .FirstOrDefaultAsync();

        return watchlist != null ? MapToDto(watchlist) : null;
    }

    public async Task<WatchlistDto> CreateWatchlistAsync(int userId, CreateWatchlistRequest request)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Watchlist name is required", nameof(request));
        }

        var duplicateExists = await _context.Watchlists
            .AnyAsync(w => w.UserId == userId && w.Name == name);

        if (duplicateExists)
        {
            throw new ArgumentException("A watchlist with this name already exists", nameof(request));
        }

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description!.Trim();

        // Get the next sort order
        var maxSortOrder = await _context.Watchlists
            .Where(w => w.UserId == userId)
            .MaxAsync(w => (int?)w.SortOrder) ?? 0;

        var watchlist = new Watchlist
        {
            UserId = userId,
            Name = name,
            Description = description,
            IsDefault = false,
            SortOrder = maxSortOrder + 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Watchlists.Add(watchlist);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created watchlist {WatchlistId} for user {UserId}", watchlist.WatchlistId, userId);

        return MapToDto(watchlist);
    }

    public async Task<WatchlistDto> UpdateWatchlistAsync(int watchlistId, int userId, UpdateWatchlistRequest request)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .FirstOrDefaultAsync();

        if (watchlist == null)
        {
            throw new InvalidOperationException("Watchlist not found");
        }

        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Watchlist name is required", nameof(request));
        }

        var duplicateExists = await _context.Watchlists
            .AnyAsync(w => w.UserId == userId && w.WatchlistId != watchlistId && w.Name == name);

        if (duplicateExists)
        {
            throw new ArgumentException("A watchlist with this name already exists", nameof(request));
        }

        var description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description!.Trim();

        watchlist.Name = name;
        watchlist.Description = description;
        watchlist.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated watchlist {WatchlistId} for user {UserId}", watchlistId, userId);

        return MapToDto(watchlist);
    }

    public async Task DeleteWatchlistAsync(int watchlistId, int userId)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .FirstOrDefaultAsync();

        if (watchlist == null)
        {
            throw new InvalidOperationException("Watchlist not found");
        }

        if (watchlist.IsDefault)
        {
            throw new InvalidOperationException("Cannot delete default watchlist");
        }

        _context.Watchlists.Remove(watchlist);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted watchlist {WatchlistId} for user {UserId}", watchlistId, userId);
    }

    public async Task<WatchlistItemDto> AddItemToWatchlistAsync(int watchlistId, int userId, AddWatchlistItemRequest request)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .FirstOrDefaultAsync();

        if (watchlist == null)
        {
            throw new InvalidOperationException("Watchlist not found");
        }

        // Check if item already exists
        var existingItem = await _context.WatchlistItems
            .Where(i => i.WatchlistId == watchlistId && i.MarketId == request.MarketId)
            .FirstOrDefaultAsync();

        if (existingItem != null)
        {
            throw new InvalidOperationException("Market is already in watchlist");
        }

        // Get the next sort order
        var maxSortOrder = await _context.WatchlistItems
            .Where(i => i.WatchlistId == watchlistId)
            .MaxAsync(i => (int?)i.SortOrder) ?? 0;

        var item = new WatchlistItem
        {
            WatchlistId = watchlistId,
            MarketId = request.MarketId,
            SortOrder = maxSortOrder + 1,
            AddedAt = DateTime.UtcNow
        };

        _context.WatchlistItems.Add(item);
        await _context.SaveChangesAsync();

        // Load the market data
        await _context.Entry(item)
            .Reference(i => i.Market)
            .LoadAsync();
        
        if (item.Market != null)
        {
            await _context.Entry(item.Market)
                .Reference(m => m.MarketStats)
                .LoadAsync();
        }

        _logger.LogInformation("Added market {MarketId} to watchlist {WatchlistId} for user {UserId}", 
            request.MarketId, watchlistId, userId);

        return MapToItemDto(item);
    }

    public async Task RemoveItemFromWatchlistAsync(int watchlistId, int userId, int marketId)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .FirstOrDefaultAsync();

        if (watchlist == null)
        {
            throw new InvalidOperationException("Watchlist not found");
        }

        var item = await _context.WatchlistItems
            .Where(i => i.WatchlistId == watchlistId && i.MarketId == marketId)
            .FirstOrDefaultAsync();

        if (item == null)
        {
            throw new InvalidOperationException("Market not found in watchlist");
        }

        _context.WatchlistItems.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Removed market {MarketId} from watchlist {WatchlistId} for user {UserId}", 
            marketId, watchlistId, userId);
    }

    public async Task UpdateWatchlistItemOrderAsync(int watchlistId, int userId, UpdateWatchlistOrderRequest request)
    {
        var watchlist = await _context.Watchlists
            .Where(w => w.WatchlistId == watchlistId && w.UserId == userId)
            .FirstOrDefaultAsync();

        if (watchlist == null)
        {
            throw new InvalidOperationException("Watchlist not found");
        }

        var items = await _context.WatchlistItems
            .Where(i => i.WatchlistId == watchlistId)
            .ToListAsync();

        foreach (var orderItem in request.Items)
        {
            var item = items.FirstOrDefault(i => i.WatchlistItemId == orderItem.WatchlistItemId);
            if (item != null)
            {
                item.SortOrder = orderItem.SortOrder;
            }
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated item order for watchlist {WatchlistId} for user {UserId}", watchlistId, userId);
    }

    public async Task<bool> IsMarketInWatchlistAsync(int userId, int marketId)
    {
        return await _context.WatchlistItems
            .AnyAsync(i => i.Watchlist.UserId == userId && i.MarketId == marketId);
    }

    private static WatchlistDto MapToDto(Watchlist watchlist)
    {
        return new WatchlistDto
        {
            WatchlistId = watchlist.WatchlistId,
            Name = watchlist.Name,
            Description = watchlist.Description,
            IsDefault = watchlist.IsDefault,
            SortOrder = watchlist.SortOrder,
            CreatedAt = watchlist.CreatedAt,
            UpdatedAt = watchlist.UpdatedAt,
            Items = watchlist.WatchlistItems?.OrderBy(i => i.SortOrder).Select(MapToItemDto).ToList() ?? new List<WatchlistItemDto>()
        };
    }

    private static WatchlistItemDto MapToItemDto(WatchlistItem item)
    {
        return new WatchlistItemDto
        {
            WatchlistItemId = item.WatchlistItemId,
            MarketId = item.MarketId,
            SortOrder = item.SortOrder,
            AddedAt = item.AddedAt,
            Market = item.Market != null ? new MarketDto
            {
                MarketId = item.Market.MarketId,
                Symbol = item.Market.Symbol,
                BaseCurrency = item.Market.BaseAsset,
                QuoteCurrency = item.Market.QuoteAsset,
                LastPrice = item.Market.MarketStats?.LastPrice,
                PriceChange24h = item.Market.MarketStats?.PriceChange24h,
                PriceChangePercent24h = item.Market.MarketStats?.PriceChange24h != null && item.Market.MarketStats?.LastPrice != null && item.Market.MarketStats.LastPrice != 0 
                    ? (item.Market.MarketStats.PriceChange24h / (item.Market.MarketStats.LastPrice - item.Market.MarketStats.PriceChange24h)) * 100 
                    : null,
                Volume24h = item.Market.MarketStats?.Volume24h,
                IsActive = item.Market.Status == "active"
            } : null
        };
    }
}

