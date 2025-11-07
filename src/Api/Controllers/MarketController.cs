using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OKX.Cosmos.Shared.Controllers;
using OKX.Cosmos.Shared.Data;
using OKX.Cosmos.Shared.DTOs;

namespace OKX.Cosmos.Api.Controllers;

[Route("api/market")]
public class MarketController : BaseApiController
{
	private readonly CosmosDbContext _context;
	private readonly ILogger<MarketController> _logger;

	public MarketController(CosmosDbContext context, ILogger<MarketController> logger)
	{
		_context = context;
		_logger = logger;
	}

	/// <summary>
	/// Aggregate market statistics for dashboard
	/// </summary>
	[HttpGet("stats")]
	public async Task<ActionResult<ApiResponse<MarketStatsAggregateDto>>> GetAggregateStats()
	{
		// caching headers per spec
		Response.Headers["Cache-Control"] = "public, s-maxage=60, stale-while-revalidate=120";

		return await ExecuteAsync(async () =>
		{
			// Basic aggregation from DB if available; fallback to zeros
			var marketsWithStats = await _context.Markets.Include(m => m.MarketStats).ToListAsync();
			var totalMarketCap = 0m;
			var totalVolume = marketsWithStats.Where(m => m.MarketStats != null)
				.Sum(m => m.MarketStats!.Volume24h ?? 0);

			var dominance = new Dictionary<string, decimal>();
			var marketCapPercentage = new Dictionary<string, decimal>();

			var btcDom = dominance.TryGetValue("btc", out var d1) ? d1 : 0m;
			var ethDom = dominance.TryGetValue("eth", out var d2) ? d2 : 0m;

			var dto = new MarketStatsAggregateDto
			{
				TotalMarketCap = totalMarketCap,
				TotalVolume = totalVolume,
				MarketCapPercentage = marketCapPercentage,
				MarketCapChangePercentage24hUsd = 0,
				ActiveCryptocurrencies = marketsWithStats.Count,
				UpcomingIcos = 0,
				OngoingIcos = 0,
				EndedIcos = 0,
				MarketCapChange24h = 0,
				VolumeChange24h = 0,
				Dominance = dominance,
				TotalVolume24h = totalVolume,
				BtcDominance = btcDom,
				EthDominance = ethDom,
				FearGreedIndex = 0,
				LastUpdated = DateTime.UtcNow.ToString("o")
			};

			_logger.LogInformation("Aggregate stats prepared: markets={Count}", marketsWithStats.Count);
			return dto;
		}, "Failed to retrieve aggregate market stats");
	}

	/// <summary>
	/// Trending coins list for secondary panels
	/// </summary>
	[HttpGet("trending")]
	public async Task<ActionResult<ApiResponse<TrendingCoinsResponseDto>>> GetTrending([FromQuery] int? limit = null)
	{
		Response.Headers["Cache-Control"] = "public, s-maxage=300, stale-while-revalidate=600";

		return await ExecuteAsync(async () =>
		{
			var markets = await _context.Markets.Include(m => m.MarketStats)
				.Where(m => m.MarketStats != null)
				.OrderByDescending(m => m.MarketStats!.Volume24h)
				.ToListAsync();

			var total = markets.Count;
			var take = Math.Max(1, limit ?? total);
			var selected = markets.Take(take).ToList();

			var coins = selected.Select((m, idx) =>
			{
				var price = m.MarketStats!.LastPrice ?? 0m;
				var change = m.MarketStats!.Change24h ?? 0m;
				var spark = new List<decimal>();
				for (var i = 0; i < 7; i++) spark.Add(price + change * (i - 3) / 6);

				return new TrendingCoinDto
				{
					Id = m.BaseAsset.ToLower(),
					Name = m.BaseAsset,
					Symbol = m.BaseAsset.ToUpper(),
					Image = string.Empty,
					Price = price,
					MarketCap = 0,
					MarketCapRank = idx + 1,
					Change24h = change,
					Sparkline = spark
				};
			}).ToList();

			var resp = new TrendingCoinsResponseDto
			{
				Coins = coins,
				Pagination = new PaginationDto
				{
					Page = 1,
					Limit = take,
					Total = total,
					TotalPages = (int)Math.Ceiling(total / (double)take)
				}
			};

			return resp;
		}, "Failed to retrieve trending coins");
	}
}