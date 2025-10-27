using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using OKX.Cosmos.Shared.DTOs;
using OKX.Cosmos.Shared.Services;

namespace OKX.Cosmos.Worker.Ingestion.Services;

public class OKXWebSocketService : IOKXWebSocketService, IDisposable
{
    private readonly ILogger<OKXWebSocketService> _logger;
    private readonly string _webSocketUrl;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly SemaphoreSlim _connectionSemaphore = new(1, 1);
    private readonly HashSet<string> _subscribedChannels = new();

    public event EventHandler<MarketDataDto>? MarketDataReceived;
    public event EventHandler<TradeDto>? TradeReceived;
    public event EventHandler<OrderBookDto>? OrderBookReceived;

    public OKXWebSocketService(IConfiguration configuration, ILogger<OKXWebSocketService> logger)
    {
        _logger = logger;
        _webSocketUrl = configuration["OKX:WebSocketUrl"] ?? "wss://ws.okx.com:8443/ws/v5/public";
    }

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        await _connectionSemaphore.WaitAsync(cancellationToken);
        try
        {
            if (_webSocket?.State == WebSocketState.Open)
                return;

            _cancellationTokenSource = new CancellationTokenSource();
            _webSocket = new ClientWebSocket();
            
            await _webSocket.ConnectAsync(new Uri(_webSocketUrl), cancellationToken);
            _logger.LogInformation("Connected to OKX WebSocket");

            // Start listening for messages
            _ = Task.Run(() => ListenForMessagesAsync(_cancellationTokenSource.Token), cancellationToken);
        }
        finally
        {
            _connectionSemaphore.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        await _connectionSemaphore.WaitAsync(cancellationToken);
        try
        {
            _cancellationTokenSource?.Cancel();
            
            if (_webSocket?.State == WebSocketState.Open)
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Stopping service", cancellationToken);
            }
            
            _webSocket?.Dispose();
            _cancellationTokenSource?.Dispose();
            _subscribedChannels.Clear();
            
            _logger.LogInformation("Disconnected from OKX WebSocket");
        }
        finally
        {
            _connectionSemaphore.Release();
        }
    }

    public async Task SubscribeToMarketDataAsync(string symbol)
    {
        var channel = $"tickers:{symbol}";
        await SubscribeToChannelAsync(channel);
    }

    public async Task SubscribeToTradesAsync(string symbol)
    {
        var channel = $"trades:{symbol}";
        await SubscribeToChannelAsync(channel);
    }

    public async Task SubscribeToOrderBookAsync(string symbol)
    {
        var channel = $"books:{symbol}";
        await SubscribeToChannelAsync(channel);
    }

    public async Task UnsubscribeFromMarketDataAsync(string symbol)
    {
        var channel = $"tickers:{symbol}";
        await UnsubscribeFromChannelAsync(channel);
    }

    public async Task UnsubscribeFromTradesAsync(string symbol)
    {
        var channel = $"trades:{symbol}";
        await UnsubscribeFromChannelAsync(channel);
    }

    public async Task UnsubscribeFromOrderBookAsync(string symbol)
    {
        var channel = $"books:{symbol}";
        await UnsubscribeFromChannelAsync(channel);
    }

    private async Task SubscribeToChannelAsync(string channel)
    {
        if (_webSocket?.State != WebSocketState.Open)
        {
            _logger.LogWarning("WebSocket is not connected. Cannot subscribe to {Channel}", channel);
            return;
        }

        if (_subscribedChannels.Contains(channel))
        {
            _logger.LogDebug("Already subscribed to {Channel}", channel);
            return;
        }

        var subscribeMessage = new
        {
            op = "subscribe",
            args = new[] { new { channel = channel.Split(':')[0], instId = channel.Split(':')[1] } }
        };

        var json = JsonSerializer.Serialize(subscribeMessage);
        var bytes = Encoding.UTF8.GetBytes(json);
        
        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        _subscribedChannels.Add(channel);
        
        _logger.LogInformation("Subscribed to {Channel}", channel);
    }

    private async Task UnsubscribeFromChannelAsync(string channel)
    {
        if (_webSocket?.State != WebSocketState.Open)
        {
            _logger.LogWarning("WebSocket is not connected. Cannot unsubscribe from {Channel}", channel);
            return;
        }

        if (!_subscribedChannels.Contains(channel))
        {
            _logger.LogDebug("Not subscribed to {Channel}", channel);
            return;
        }

        var unsubscribeMessage = new
        {
            op = "unsubscribe",
            args = new[] { new { channel = channel.Split(':')[0], instId = channel.Split(':')[1] } }
        };

        var json = JsonSerializer.Serialize(unsubscribeMessage);
        var bytes = Encoding.UTF8.GetBytes(json);
        
        await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        _subscribedChannels.Remove(channel);
        
        _logger.LogInformation("Unsubscribed from {Channel}", channel);
    }

    private async Task ListenForMessagesAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[4096];
        
        try
        {
            while (_webSocket?.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    await ProcessMessageAsync(message);
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogInformation("WebSocket connection closed by server");
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("WebSocket listening cancelled");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in WebSocket message listening");
        }
    }

    private async Task ProcessMessageAsync(string message)
    {
        try
        {
            var jsonDoc = JsonDocument.Parse(message);
            
            if (!jsonDoc.RootElement.TryGetProperty("arg", out var argElement) ||
                !jsonDoc.RootElement.TryGetProperty("data", out var dataElement))
            {
                return;
            }

            if (!argElement.TryGetProperty("channel", out var channelElement) ||
                !argElement.TryGetProperty("instId", out var instIdElement))
            {
                return;
            }

            var channel = channelElement.GetString();
            var symbol = instIdElement.GetString();

            if (string.IsNullOrEmpty(channel) || string.IsNullOrEmpty(symbol))
                return;

            switch (channel)
            {
                case "tickers":
                    await ProcessTickerDataAsync(symbol, dataElement);
                    break;
                case "trades":
                    await ProcessTradeDataAsync(symbol, dataElement);
                    break;
                case "books":
                    await ProcessOrderBookDataAsync(symbol, dataElement);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing WebSocket message: {Message}", message);
        }
    }

    private async Task ProcessTickerDataAsync(string symbol, JsonElement dataElement)
    {
        foreach (var item in dataElement.EnumerateArray())
        {
            var marketData = new MarketDataDto
            {
                Symbol = symbol,
                UpdatedAt = DateTime.UtcNow
            };

            if (item.TryGetProperty("last", out var lastPrice))
                marketData.LastPrice = decimal.TryParse(lastPrice.GetString(), out var last) ? last : null;

            if (item.TryGetProperty("open24h", out var open24h) && marketData.LastPrice.HasValue)
            {
                var open = decimal.TryParse(open24h.GetString(), out var openVal) ? openVal : 0;
                if (open > 0)
                    marketData.Change24h = ((marketData.LastPrice.Value - open) / open) * 100;
            }

            if (item.TryGetProperty("high24h", out var high24h))
                marketData.High24h = decimal.TryParse(high24h.GetString(), out var high) ? high : null;

            if (item.TryGetProperty("low24h", out var low24h))
                marketData.Low24h = decimal.TryParse(low24h.GetString(), out var low) ? low : null;

            if (item.TryGetProperty("vol24h", out var vol24h))
                marketData.Volume24h = decimal.TryParse(vol24h.GetString(), out var volume) ? volume : null;

            MarketDataReceived?.Invoke(this, marketData);
        }
        
        await Task.CompletedTask;
    }

    private async Task ProcessTradeDataAsync(string symbol, JsonElement dataElement)
    {
        foreach (var item in dataElement.EnumerateArray())
        {
            if (item.TryGetProperty("tradeId", out var tradeId) &&
                item.TryGetProperty("px", out var price) &&
                item.TryGetProperty("sz", out var size) &&
                item.TryGetProperty("side", out var side) &&
                item.TryGetProperty("ts", out var timestamp))
            {
                var ts = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(timestamp.GetString() ?? "0")).DateTime;
                
                var trade = new TradeDto
                {
                    Symbol = symbol,
                    TradeId = tradeId.GetString() ?? "",
                    Price = decimal.Parse(price.GetString() ?? "0"),
                    Qty = decimal.Parse(size.GetString() ?? "0"),
                    Side = side.GetString() ?? "",
                    Ts = ts
                };

                TradeReceived?.Invoke(this, trade);
            }
        }
        
        await Task.CompletedTask;
    }

    private async Task ProcessOrderBookDataAsync(string symbol, JsonElement dataElement)
    {
        foreach (var item in dataElement.EnumerateArray())
        {
            var orderBook = new OrderBookDto
            {
                Symbol = symbol,
                Ts = DateTime.UtcNow,
                Bids = new List<OrderBookLevel>(),
                Asks = new List<OrderBookLevel>()
            };

            if (item.TryGetProperty("bids", out var bidsElement))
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

            if (item.TryGetProperty("asks", out var asksElement))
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

            OrderBookReceived?.Invoke(this, orderBook);
        }
        
        await Task.CompletedTask;
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _webSocket?.Dispose();
        _cancellationTokenSource?.Dispose();
        _connectionSemaphore.Dispose();
    }
}