using OKX.Cosmos.Shared.DTOs;

namespace OKX.Cosmos.Shared.Services;

public interface IOKXApiService
{
    Task<IEnumerable<MarketListDto>> GetMarketsAsync();
    Task<IEnumerable<CandleDto>> GetCandlesAsync(string symbol, string interval = "1m", int limit = 100);
    Task<IEnumerable<TradeDto>> GetTradesAsync(string symbol, int limit = 100);
    Task<OrderBookDto> GetOrderBookAsync(string symbol, int depth = 20);
    Task<MarketDataDto> GetMarketStatsAsync(string symbol);
}

public interface IOKXWebSocketService
{
    event EventHandler<MarketDataDto>? MarketDataReceived;
    event EventHandler<TradeDto>? TradeReceived;
    event EventHandler<OrderBookDto>? OrderBookReceived;
    
    Task StartAsync(CancellationToken cancellationToken = default);
    Task StopAsync(CancellationToken cancellationToken = default);
    Task SubscribeToMarketDataAsync(string symbol);
    Task SubscribeToTradesAsync(string symbol);
    Task SubscribeToOrderBookAsync(string symbol);
    Task UnsubscribeFromMarketDataAsync(string symbol);
    Task UnsubscribeFromTradesAsync(string symbol);
    Task UnsubscribeFromOrderBookAsync(string symbol);
}