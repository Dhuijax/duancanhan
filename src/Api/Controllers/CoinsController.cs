using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/coins")]
public class CoinsController : BaseApiController
{
	private readonly CosmosDbContext _context;
	private readonly ILogger<CoinsController> _logger;

	public CoinsController(CosmosDbContext context, ILogger<CoinsController> logger)
	{
		_context = context;
		_logger = logger;
	}

	/// <summary>
	/// Paginated list of coins with normalized fields
	/// </summary>
	[HttpGet]
	public async Task<ActionResult<ApiResponse<CoinsListResponseDto>>> GetCoins(
		[FromQuery] int page = 1,
		[FromQuery] int limit = 10,
		[FromQuery] string sortBy = "market_cap",
		[FromQuery] string sortOrder = "desc",
		[FromQuery] string? category = null,
		[FromQuery] string? search = null,
		[FromQuery] bool sparkline = false)
	{
		Response.Headers["Cache-Control"] = "public, s-maxage=30, stale-while-revalidate=60";

		return await ExecuteAsync(async () =>
		{
			page = page < 1 ? 1 : page;
			limit = limit < 1 || limit > 250 ? 10 : limit;

			var query = _context.Markets.Include(m => m.MarketStats).AsQueryable();
			if (!string.IsNullOrWhiteSpace(search))
				query = query.Where(m => m.BaseAsset.Contains(search) || m.Symbol.Contains(search));

			var total = await query.CountAsync();
			var items = await query
				.Skip((page - 1) * limit)
				.Take(limit)
				.ToListAsync();

			Func<decimal?, decimal?, int> cmpDesc = (a, b) => decimal.Compare(b ?? 0, a ?? 0);
			Func<decimal?, decimal?, int> cmpAsc = (a, b) => decimal.Compare(a ?? 0, b ?? 0);

			items = sortBy switch
			{
				"price" => (sortOrder == "asc" ? items.OrderBy(m => m.MarketStats!.LastPrice) : items.OrderByDescending(m => m.MarketStats!.LastPrice)).ToList(),
				"volume" => (sortOrder == "asc" ? items.OrderBy(m => m.MarketStats!.Volume24h) : items.OrderByDescending(m => m.MarketStats!.Volume24h)).ToList(),
				"change_24h" => (sortOrder == "asc" ? items.OrderBy(m => m.MarketStats!.Change24h) : items.OrderByDescending(m => m.MarketStats!.Change24h)).ToList(),
				_ => items
			};

			var coins = items.Select((m, idx) =>
			{
				var price = m.MarketStats?.LastPrice ?? 0m;
				var change24h = m.MarketStats?.Change24h ?? 0m;
				List<decimal>? series = null;
				if (sparkline)
				{
					series = new List<decimal>();
					for (var i = 0; i < 7; i++) series.Add(price + change24h * (i - 3) / 6);
				}

				return new CoinListItemDto
				{
					Id = m.BaseAsset.ToLower(),
					Name = m.BaseAsset,
					Symbol = m.BaseAsset.ToUpper(),
					Image = string.Empty,
					Price = price,
					MarketCap = 0,
					Change24h = change24h,
					Change7d = null,
					Change30d = null,
					MarketCapRank = ((page - 1) * limit) + (idx + 1),
					CirculatingSupply = 0,
					MaxSupply = null,
					LastUpdated = DateTime.UtcNow.ToString("o"),
					Sparkline = series
				};
			}).ToList();

			var resp = new CoinsListResponseDto
			{
				Coins = coins,
				Pagination = new PaginationDto
				{
					Page = page,
					Limit = limit,
					Total = total,
					TotalPages = (int)Math.Ceiling(total / (double)limit)
				}
			};

			return resp;
		}, "Failed to retrieve coins list");
	}

	/// <summary>
	/// Time-series history for a specific coin
	/// </summary>
	[HttpGet("{id}/history")]
	public async Task<ActionResult<ApiResponse<CoinHistoryResponseDto>>> GetCoinHistory(
		string id,
		[FromQuery] string period = "24h",
		[FromQuery] int page = 1,
		[FromQuery] int limit = 100)
	{
		// Cache per period per spec
		var cacheMap = new Dictionary<string, string>
		{
			{"1h", "public, s-maxage=30"},
			{"24h", "public, s-maxage=120"},
			{"7d", "public, s-maxage=600"},
			{"30d", "public, s-maxage=1800"},
			{"90d", "public, s-maxage=3600"},
			{"1y", "public, s-maxage=7200"}
		};
		Response.Headers["Cache-Control"] = cacheMap.ContainsKey(period) ? cacheMap[period] : "public, s-maxage=120";

		return await ExecuteAsync(() =>
		{
			var supported = new[] { "1h", "24h", "7d" };
			if (!supported.Contains(period))
			{
				throw new ArgumentException("INVALID_PERIOD");
			}

			var symbol = id.ToUpper();
			var hourlyCount = period == "1h" ? 1 : period == "24h" ? 24 : 168;
			page = page < 1 ? 1 : page;
			limit = limit < 1 || limit > 1000 ? 100 : limit;

			var points = new List<CoinHistoryPointDto>();
			var now = DateTimeOffset.UtcNow;
			for (var i = 0; i < Math.Min(hourlyCount, limit); i++)
			{
				var ts = now.AddHours(-(hourlyCount - i)).ToUnixTimeMilliseconds();
				points.Add(new CoinHistoryPointDto
				{
					Timestamp = ts,
					Price = 0,
					Volume = 0,
					MarketCap = 0
				});
			}

			var resp = new CoinHistoryResponseDto
			{
				History = points,
				Period = period,
				Symbol = symbol,
				TotalCount = hourlyCount,
				Page = page,
				Limit = limit,
				HasMore = hourlyCount > page * limit
			};

			return Task.FromResult(resp);
		}, "Failed to retrieve coin history");
	}
}