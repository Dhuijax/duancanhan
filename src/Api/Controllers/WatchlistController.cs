using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;
using System.Security.Claims;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/[controller]")]
[Authorize]
public class WatchlistController : BaseApiController
{
    private readonly IWatchlistService _watchlistService;
    private readonly ILogger<WatchlistController> _logger;

    public WatchlistController(IWatchlistService watchlistService, ILogger<WatchlistController> logger)
    {
        _watchlistService = watchlistService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<WatchlistDto>>> GetWatchlists()
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var watchlists = await _watchlistService.GetUserWatchlistsAsync(userId.Value);
            return Ok(watchlists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting watchlists for user {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting watchlists" });
        }
    }

    [HttpGet("{watchlistId}")]
    public async Task<ActionResult<WatchlistDto>> GetWatchlist(int watchlistId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var watchlist = await _watchlistService.GetWatchlistAsync(watchlistId, userId.Value);
            
            if (watchlist == null)
            {
                return NotFound(new { message = "Watchlist not found" });
            }

            return Ok(watchlist);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting watchlist {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while getting watchlist" });
        }
    }

    [HttpPost]
    public async Task<ActionResult<WatchlistDto>> CreateWatchlist([FromBody] CreateWatchlistRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var watchlist = await _watchlistService.CreateWatchlistAsync(userId.Value, request);
            return CreatedAtAction(nameof(GetWatchlist), new { watchlistId = watchlist.WatchlistId }, watchlist);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Create watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating watchlist for user {UserId}", GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while creating watchlist" });
        }
    }

    [HttpPut("{watchlistId}")]
    public async Task<ActionResult<WatchlistDto>> UpdateWatchlist(int watchlistId, [FromBody] UpdateWatchlistRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var watchlist = await _watchlistService.UpdateWatchlistAsync(watchlistId, userId.Value, request);
            
            if (watchlist == null)
            {
                return NotFound(new { message = "Watchlist not found" });
            }

            return Ok(watchlist);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Update watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Update watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating watchlist {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while updating watchlist" });
        }
    }

    [HttpDelete("{watchlistId}")]
    public async Task<ActionResult> DeleteWatchlist(int watchlistId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            await _watchlistService.DeleteWatchlistAsync(watchlistId, userId.Value);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Delete watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting watchlist {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while deleting watchlist" });
        }
    }

    [HttpPost("{watchlistId}/items")]
    public async Task<ActionResult<WatchlistItemDto>> AddItemToWatchlist(int watchlistId, [FromBody] AddWatchlistItemRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var item = await _watchlistService.AddItemToWatchlistAsync(watchlistId, userId.Value, request);
            return Ok(item);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Add item to watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error adding item to watchlist {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while adding item to watchlist" });
        }
    }

    [HttpDelete("{watchlistId}/items/{marketId}")]
    public async Task<ActionResult> RemoveItemFromWatchlist(int watchlistId, int marketId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            await _watchlistService.RemoveItemFromWatchlistAsync(watchlistId, userId.Value, marketId);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Remove item from watchlist failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing item from watchlist {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while removing item from watchlist" });
        }
    }

    [HttpPut("{watchlistId}/items/order")]
    public async Task<ActionResult> UpdateWatchlistItemOrder(int watchlistId, [FromBody] UpdateWatchlistOrderRequest request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            await _watchlistService.UpdateWatchlistItemOrderAsync(watchlistId, userId.Value, request);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("Update watchlist order failed for user {UserId}: {Error}", GetCurrentUserId(), ex.Message);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating watchlist order {WatchlistId} for user {UserId}", watchlistId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while updating watchlist order" });
        }
    }

    [HttpGet("check/{marketId}")]
    public async Task<ActionResult<bool>> IsMarketInWatchlist(int marketId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized(new { message = "User not found" });
            }

            var isInWatchlist = await _watchlistService.IsMarketInWatchlistAsync(userId.Value, marketId);
            return Ok(new { isInWatchlist });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if market {MarketId} is in watchlist for user {UserId}", marketId, GetCurrentUserId());
            return StatusCode(500, new { message = "An error occurred while checking watchlist" });
        }
    }


}

