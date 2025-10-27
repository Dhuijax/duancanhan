using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Models;

namespace OKX.Cosmos.Shared.Services;

public interface IMarketDataService
{
    Task<List<MarketData>> GetMarketsAsync();
    Task<List<MarketData>> GetTopMarketsAsync(int count = 10);
    Task<MarketDataDto?> GetMarketDataAsync(string symbol);
    Task<OrderBook?> GetOrderBookAsync(string symbol);
    Task<IEnumerable<TradeDto>> GetRecentTradesAsync(string symbol, int limit = 50);
    Task<List<CandleData>> GetCandleDataAsync(string symbol, string timeframe);
}