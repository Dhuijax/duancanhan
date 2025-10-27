using System.Text.Json;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Worker.Ingestion.Services;

public class OKXApiService : IOKXApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OKXApiService> _logger;
    private readonly string _baseUrl;

    public OKXApiService(HttpClient httpClient, IConfiguration configuration, ILogger<OKXApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = configuration["OKX:BaseUrl"] ?? "https://www.okx.com";
        
        _httpClient.BaseAddress = new Uri(_baseUrl);
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "OKX-Cosmos/1.0");
    }

    public async Task<IEnumerable<MarketListDto>> GetMarketsAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync("/api/v5/public/instruments?instType=SPOT");
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            var jsonDoc = JsonDocument.Parse(content);
            
            if (!jsonDoc.RootElement.TryGetProperty("data", out var dataElement))
            {
                return Enumerable.Empty<MarketListDto>();
            }

            var markets = new List<MarketListDto>();
            foreach (var item in dataElement.EnumerateArray())
            {
                if (item.TryGetProperty("instId", out var instId) &&
                    item.TryGetProperty("baseCcy", out var baseCcy) &&
                    item.TryGetProperty("quoteCcy", out var quoteCcy) &&
                    item.TryGetProperty("state", out var state))
                {
                    markets.Add(new MarketListDto
                    {
                        Symbol = instId.GetString() ?? "",
                        BaseAsset = baseCcy.GetString() ?? "",
                        QuoteAsset = quoteCcy.GetString() ?? "",
                        Status = state.GetString() ?? "active"
                    });
                }
            }

            return markets;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching markets from OKX API");
            return Enumerable.Empty<MarketListDto>();
        }
    }

    public async Task<IEnumerable<CandleDto>> GetCandlesAsync(string symbol, string interval = "1m", int limit = 100)
    {
        try
        {
            var bar = interval switch
            {
                "1m" => "1m",
                "5m" => "5m",
                "1h" => "1H",
                _ => "1m"
            };

            var response = await _httpClient.GetAsync($"/api/v5/market/candles?instId={symbol}&bar={bar}&limit={limit}");
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            var jsonDoc = JsonDocument.Parse(content);
            
            if (!jsonDoc.RootElement.TryGetProperty("data", out var dataElement))
            {
                return Enumerable.Empty<CandleDto>();
            }

            var candles = new List<CandleDto>();
            foreach (var item in dataElement.EnumerateArray())
            {
                if (item.GetArrayLength() >= 6)
                {
                    var ts = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(item[0].GetString() ?? "0")).DateTime;
                    
                    candles.Add(new CandleDto
                    {
                        Symbol = symbol,
                        Ts = ts,
                        Open = decimal.TryParse(item[1].GetString(), out var open) ? open : null,
                        High = decimal.TryParse(item[2].GetString(), out var high) ? high : null,
                        Low = decimal.TryParse(item[3].GetString(), out var low) ? low : null,
                        Close = decimal.TryParse(item[4].GetString(), out var close) ? close : null,
                        Volume = decimal.TryParse(item[5].GetString(), out var volume) ? volume : null
                    });
                }
            }

            return candles.OrderBy(c => c.Ts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching candles for {Symbol} from OKX API", symbol);
            return Enumerable.Empty<CandleDto>();
        }
    }

    public async Task<IEnumerable<TradeDto>> GetTradesAsync(string symbol, int limit = 100)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/v5/market/trades?instId={symbol}&limit={limit}");
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            var jsonDoc = JsonDocument.Parse(content);
            
            if (!jsonDoc.RootElement.TryGetProperty("data", out var dataElement))
            {
                return Enumerable.Empty<TradeDto>();
            }

            var trades = new List<TradeDto>();
            foreach (var item in dataElement.EnumerateArray())
            {
                if (item.TryGetProperty("tradeId", out var tradeId) &&
                    item.TryGetProperty("px", out var price) &&
                    item.TryGetProperty("sz", out var size) &&
                    item.TryGetProperty("side", out var side) &&
                    item.TryGetProperty("ts", out var timestamp))
                {
                    var ts = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(timestamp.GetString() ?? "0")).DateTime;
                    
                    trades.Add(new TradeDto
                    {
                        Symbol = symbol,
                        TradeId = tradeId.GetString() ?? "",
                        Price = decimal.Parse(price.GetString() ?? "0"),
                        Qty = decimal.Parse(size.GetString() ?? "0"),
                        Side = side.GetString() ?? "",
                        Ts = ts
                    });
                }
            }

            return trades.OrderByDescending(t => t.Ts);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching trades for {Symbol} from OKX API", symbol);
            return Enumerable.Empty<TradeDto>();
        }
    }

    public async Task<OrderBookDto> GetOrderBookAsync(string symbol, int depth = 20)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/v5/market/books?instId={symbol}&sz={depth}");
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            var jsonDoc = JsonDocument.Parse(content);
            
            if (!jsonDoc.RootElement.TryGetProperty("data", out var dataElement) ||
                !dataElement.EnumerateArray().Any())
            {
                return new OrderBookDto { Symbol = symbol, Ts = DateTime.UtcNow };
            }

            var bookData = dataElement.EnumerateArray().First();
            var orderBook = new OrderBookDto
            {
                Symbol = symbol,
                Ts = DateTime.UtcNow,
                Bids = new List<OrderBookLevel>(),
                Asks = new List<OrderBookLevel>()
            };

            if (bookData.TryGetProperty("bids", out var bidsElement))
            {
                foreach (var bid in bidsElement.EnumerateArray())
                {
                    if (bid.GetArrayLength() >= 2)
                    {
                        orderBook.Bids.Add(new OrderBookLevel
                        {
                            Price = decimal.Parse(bid[0].GetString() ?? "0"),
                            Size = decimal.Parse(bid[1].GetString() ?? "0")
                        });
                    }
                }
            }

            if (bookData.TryGetProperty("asks", out var asksElement))
            {
                foreach (var ask in asksElement.EnumerateArray())
                {
                    if (ask.GetArrayLength() >= 2)
                    {
                        orderBook.Asks.Add(new OrderBookLevel
                        {
                            Price = decimal.Parse(ask[0].GetString() ?? "0"),
                            Size = decimal.Parse(ask[1].GetString() ?? "0")
                        });
                    }
                }
            }

            return orderBook;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching order book for {Symbol} from OKX API", symbol);
            return new OrderBookDto { Symbol = symbol, Ts = DateTime.UtcNow };
        }
    }

    public async Task<MarketDataDto> GetMarketStatsAsync(string symbol)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/v5/market/ticker?instId={symbol}");
            response.EnsureSuccessStatusCode();
            
            var content = await response.Content.ReadAsStringAsync();
            using var jsonDoc = JsonDocument.Parse(content);
            
            if (!jsonDoc.RootElement.TryGetProperty("data", out var dataElement) ||
                !dataElement.EnumerateArray().Any())
            {
                return new MarketDataDto { Symbol = symbol, UpdatedAt = DateTime.UtcNow };
            }

            var tickerData = dataElement.EnumerateArray().First();
            var marketData = new MarketDataDto
            {
                Symbol = symbol,
                UpdatedAt = DateTime.UtcNow
            };

            if (tickerData.TryGetProperty("last", out var lastElement) &&
                decimal.TryParse(lastElement.GetString(), out var lastPrice))
            {
                marketData.LastPrice = lastPrice;
            }

            if (tickerData.TryGetProperty("open24h", out var openElement) &&
                decimal.TryParse(openElement.GetString(), out var openPrice) &&
                marketData.LastPrice.HasValue)
            {
                marketData.Change24h = marketData.LastPrice.Value - openPrice;
            }

            if (tickerData.TryGetProperty("high24h", out var highElement) &&
                decimal.TryParse(highElement.GetString(), out var highPrice))
            {
                marketData.High24h = highPrice;
            }

            if (tickerData.TryGetProperty("low24h", out var lowElement) &&
                decimal.TryParse(lowElement.GetString(), out var lowPrice))
            {
                marketData.Low24h = lowPrice;
            }

            if (tickerData.TryGetProperty("vol24h", out var volumeElement) &&
                decimal.TryParse(volumeElement.GetString(), out var volume24h))
            {
                marketData.Volume24h = volume24h;
            }

            return marketData;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching market stats for {Symbol} from OKX API", symbol);
            return new MarketDataDto { Symbol = symbol, UpdatedAt = DateTime.UtcNow };
        }
    }
}
