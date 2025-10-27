using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Shared.Services;

public interface IWatchlistService
{
    Task<IEnumerable<WatchlistDto>> GetUserWatchlistsAsync(int userId);
    Task<WatchlistDto?> GetWatchlistAsync(int watchlistId, int userId);
    Task<WatchlistDto> CreateWatchlistAsync(int userId, CreateWatchlistRequest request);
    Task<WatchlistDto> UpdateWatchlistAsync(int watchlistId, int userId, UpdateWatchlistRequest request);
    Task DeleteWatchlistAsync(int watchlistId, int userId);
    Task<WatchlistItemDto> AddItemToWatchlistAsync(int watchlistId, int userId, AddWatchlistItemRequest request);
    Task RemoveItemFromWatchlistAsync(int watchlistId, int userId, int marketId);
    Task UpdateWatchlistItemOrderAsync(int watchlistId, int userId, UpdateWatchlistOrderRequest request);
    Task<bool> IsMarketInWatchlistAsync(int userId, int marketId);
}

public class WatchlistDto
{
    public int WatchlistId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<WatchlistItemDto> Items { get; set; } = new();
}

public class WatchlistItemDto
{
    public int WatchlistItemId { get; set; }
    public int MarketId { get; set; }
    public int SortOrder { get; set; }
    public DateTime AddedAt { get; set; }
    public MarketDto? Market { get; set; }
}

public class CreateWatchlistRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateWatchlistRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class AddWatchlistItemRequest
{
    public int MarketId { get; set; }
}

public class UpdateWatchlistOrderRequest
{
    public List<WatchlistItemOrderDto> Items { get; set; } = new();
}

public class WatchlistItemOrderDto
{
    public int WatchlistItemId { get; set; }
    public int SortOrder { get; set; }
}