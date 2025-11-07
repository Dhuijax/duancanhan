using System.Text.Json.Serialization;

namespace OKX.Cosmos.Shared.DTOs;

public class MarketStatsAggregateDto
{
	public decimal TotalMarketCap { get; set; }
	public decimal TotalVolume { get; set; }
	public Dictionary<string, decimal> MarketCapPercentage { get; set; } = new();
	public decimal MarketCapChangePercentage24hUsd { get; set; }
	public int ActiveCryptocurrencies { get; set; }
	public int UpcomingIcos { get; set; }
	public int OngoingIcos { get; set; }
	public int EndedIcos { get; set; }
	public decimal MarketCapChange24h { get; set; }
	public decimal VolumeChange24h { get; set; }
	public Dictionary<string, decimal> Dominance { get; set; } = new();
	public decimal TotalVolume24h { get; set; }
	public decimal BtcDominance { get; set; }
	public decimal EthDominance { get; set; }
	public int FearGreedIndex { get; set; }
	public string LastUpdated { get; set; } = string.Empty;
}

public class TrendingCoinDto
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Symbol { get; set; } = string.Empty;
	public string Image { get; set; } = string.Empty;
	public decimal Price { get; set; }
	public decimal MarketCap { get; set; }
	public int MarketCapRank { get; set; }
	public decimal Change24h { get; set; }
	public List<decimal> Sparkline { get; set; } = new();
}

public class TrendingCoinsResponseDto
{
	public List<TrendingCoinDto> Coins { get; set; } = new();
	public PaginationDto Pagination { get; set; } = new();
}

public class PaginationDto
{
	public int Page { get; set; }
	public int Limit { get; set; }
	public int Total { get; set; }
	public int TotalPages { get; set; }
}

public class CoinListItemDto
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Symbol { get; set; } = string.Empty;
	public string Image { get; set; } = string.Empty;
	public decimal Price { get; set; }
	public decimal MarketCap { get; set; }
	public decimal Change24h { get; set; }
	public decimal? Change7d { get; set; }
	public decimal? Change30d { get; set; }
	public int MarketCapRank { get; set; }
	public decimal CirculatingSupply { get; set; }
	public decimal? MaxSupply { get; set; }
	public string LastUpdated { get; set; } = string.Empty;
	public List<decimal>? Sparkline { get; set; }
}

public class CoinsListResponseDto
{
	public List<CoinListItemDto> Coins { get; set; } = new();
	public PaginationDto Pagination { get; set; } = new();
}

public class CoinHistoryPointDto
{
	public long Timestamp { get; set; }
	public decimal Price { get; set; }
	public decimal Volume { get; set; }
	public decimal MarketCap { get; set; }
}

public class CoinHistoryResponseDto
{
	public List<CoinHistoryPointDto> History { get; set; } = new();
	public string Period { get; set; } = string.Empty;
	public string Symbol { get; set; } = string.Empty;
	public int TotalCount { get; set; }
	public int Page { get; set; }
	public int Limit { get; set; }
	public bool HasMore { get; set; }
}