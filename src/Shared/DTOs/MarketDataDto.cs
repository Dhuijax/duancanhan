namespace OKX.Cosmos.Shared.DTOs;

public class MarketDataDto
{
    public string Symbol { get; set; } = string.Empty;
    public decimal? LastPrice { get; set; }
    public decimal? Change24h { get; set; }
    public decimal? High24h { get; set; }
    public decimal? Low24h { get; set; }
    public decimal? Volume24h { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class TradeDto
{
    public string Symbol { get; set; } = string.Empty;
    public string TradeId { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Qty { get; set; }
    public decimal Size { get; set; }
    public string Side { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public DateTime Ts { get; set; }
}

public class OrderBookDto
{
    public string Symbol { get; set; } = string.Empty;
    public List<OrderBookLevel> Bids { get; set; } = new();
    public List<OrderBookLevel> Asks { get; set; } = new();
    public DateTime UpdatedAt { get; set; }
    public DateTime Ts { get; set; }
}

public class OrderBookLevel
{
    public decimal Price { get; set; }
    public decimal Size { get; set; }
}

public class CandleDto
{
    public string Symbol { get; set; } = string.Empty;
    public DateTime Ts { get; set; }
    public decimal? Open { get; set; }
    public decimal? High { get; set; }
    public decimal? Low { get; set; }
    public decimal? Close { get; set; }
    public decimal? Volume { get; set; }
    public int? TradesCount { get; set; }
}

public class MarketListDto
{
    public int MarketId { get; set; }
    public string Symbol { get; set; } = string.Empty;
    public string BaseAsset { get; set; } = string.Empty;
    public string QuoteAsset { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public MarketStatsDto? Stats { get; set; }
}

public class MarketStatsDto
{
    public decimal? LastPrice { get; set; }
    public decimal? Change24h { get; set; }
    public decimal? High24h { get; set; }
    public decimal? Low24h { get; set; }
    public decimal? Volume24h { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MarketListResponseDto
{
    public List<MarketListDto> Markets { get; set; } = new();
    public int Total { get; set; }
    public DateTime LastUpdated { get; set; }
}

public class MarketData
    {
        public string Symbol { get; set; } = string.Empty;
        public string BaseCurrency { get; set; } = string.Empty;
        public string QuoteCurrency { get; set; } = string.Empty;
        public decimal? LastPrice { get; set; }
        public decimal? PriceChange24h { get; set; }
        public decimal? Volume24h { get; set; }
        public decimal? MarketCap { get; set; }
        public decimal? High24h { get; set; }
        public decimal? Low24h { get; set; }
        public DateTime LastUpdated { get; set; }
    }

public class CandleData
{
    public DateTime Timestamp { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public decimal Volume { get; set; }
}