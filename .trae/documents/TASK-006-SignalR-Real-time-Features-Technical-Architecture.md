# TASK-006: SignalR Real-time Features - Technical Architecture Document

## 1. Architecture Design

```mermaid
graph TD
    A[React Frontend] --> B[SignalR Client]
    B --> C[SignalR Hub Connection]
    C --> D[ASP.NET Core SignalR Hub]
    
    B --> E[Real-time Store Manager]
    E --> F[Zustand Stores]
    E --> G[SWR Cache]
    
    D --> H[Market Data Service]
    D --> I[Alert Service]
    D --> J[Portfolio Service]
    
    H --> K[External Market API]
    I --> L[Database - Alerts]
    J --> M[Database - Portfolio]
    
    N[Background Worker] --> D
    N --> O[Price Monitoring Service]
    
    subgraph "Frontend Layer"
        A
        B
        E
        F
        G
    end
    
    subgraph "SignalR Layer"
        C
        D
    end
    
    subgraph "Backend Services"
        H
        I
        J
        N
        O
    end
    
    subgraph "Data Layer"
        K
        L
        M
    end
```

## 2. Technology Description

- **Frontend**: React@19 + TypeScript@5 + @microsoft/signalr@8
- **Real-time Communication**: SignalR with WebSocket transport and fallback support
- **State Management**: Zustand stores with real-time synchronization
- **Data Fetching**: SWR with real-time cache invalidation
- **Backend**: ASP.NET Core 8.0 SignalR Hubs
- **Authentication**: JWT Bearer tokens with SignalR authentication
- **Performance**: Message throttling, connection pooling, and efficient broadcasting

## 3. Route Definitions

| Route | Purpose |
|-------|---------|
| /real-time-dashboard | Main real-time features dashboard with live market data and portfolio updates |
| /market-live | Live market data streaming page with real-time price charts and statistics |
| /alerts-center | Price alerts management with real-time notification center |
| /portfolio-live | Live portfolio tracking with real-time value updates and performance metrics |
| /connection-status | SignalR connection management and diagnostic tools |

## 4. SignalR Hub Definitions

### 4.1 Market Data Hub

**Hub Endpoint**: `/hubs/marketdata`

**Client Methods** (Frontend receives):
```typescript
// Real-time price updates
onPriceUpdate(data: {
  symbol: string
  price: number
  change24h: number
  volume24h: number
  timestamp: number
})

// Market statistics updates
onMarketStatsUpdate(data: {
  totalMarketCap: number
  totalVolume24h: number
  btcDominance: number
  activeCryptocurrencies: number
  timestamp: number
})

// Trending coins updates
onTrendingCoinsUpdate(data: {
  coins: Array<{
    id: string
    symbol: string
    name: string
    price: number
    change24h: number
    rank: number
  }>
  timestamp: number
})
```

**Server Methods** (Frontend calls):
```typescript
// Subscribe to specific coin updates
subscribeToCoins(symbols: string[]): Promise<void>

// Unsubscribe from coin updates
unsubscribeFromCoins(symbols: string[]): Promise<void>

// Subscribe to market statistics
subscribeToMarketStats(): Promise<void>

// Subscribe to trending coins
subscribeToTrendingCoins(): Promise<void>
```

### 4.2 User Alerts Hub

**Hub Endpoint**: `/hubs/alerts`

**Client Methods** (Frontend receives):
```typescript
// Price alert triggered
onAlertTriggered(data: {
  alertId: string
  coinId: string
  symbol: string
  triggerPrice: number
  currentPrice: number
  alertType: 'above' | 'below' | 'change'
  message: string
  timestamp: number
})

// Alert status update
onAlertStatusUpdate(data: {
  alertId: string
  status: 'active' | 'triggered' | 'disabled'
  timestamp: number
})
```

**Server Methods** (Frontend calls):
```typescript
// Subscribe to user alerts
subscribeToUserAlerts(): Promise<void>

// Create new price alert
createAlert(alert: {
  coinId: string
  alertType: 'above' | 'below' | 'change'
  targetPrice?: number
  changePercentage?: number
}): Promise<string>

// Delete price alert
deleteAlert(alertId: string): Promise<void>
```

### 4.3 Portfolio Hub

**Hub Endpoint**: `/hubs/portfolio`

**Client Methods** (Frontend receives):
```typescript
// Portfolio value update
onPortfolioUpdate(data: {
  totalValue: number
  totalChange24h: number
  totalChangePercent24h: number
  holdings: Array<{
    coinId: string
    symbol: string
    amount: number
    currentPrice: number
    value: number
    change24h: number
  }>
  timestamp: number
})

// Individual holding update
onHoldingUpdate(data: {
  coinId: string
  symbol: string
  currentPrice: number
  change24h: number
  timestamp: number
})
```

**Server Methods** (Frontend calls):
```typescript
// Subscribe to portfolio updates
subscribeToPortfolio(): Promise<void>

// Update holding amount
updateHolding(coinId: string, amount: number): Promise<void>

// Add new holding
addHolding(coinId: string, amount: number, purchasePrice: number): Promise<void>

// Remove holding
removeHolding(coinId: string): Promise<void>
```

## 5. Frontend SignalR Implementation

### 5.1 SignalR Client Configuration

```typescript
// SignalR connection configuration
export const signalRConfig = {
  baseUrl: process.env.NEXT_PUBLIC_SIGNALR_URL || 'http://localhost:5000',
  hubs: {
    marketData: '/hubs/marketdata',
    alerts: '/hubs/alerts',
    portfolio: '/hubs/portfolio'
  },
  options: {
    transport: HttpTransportType.WebSockets | HttpTransportType.ServerSentEvents,
    skipNegotiation: false,
    withCredentials: true,
    accessTokenFactory: () => getAuthToken(),
    logger: LogLevel.Information
  },
  reconnection: {
    automaticReconnect: {
      nextRetryDelayInMilliseconds: (retryContext) => {
        return Math.min(1000 * Math.pow(2, retryContext.previousRetryCount), 30000)
      }
    },
    maxRetries: 10,
    retryDelayMs: [1000, 2000, 5000, 10000, 30000]
  }
}
```

### 5.2 Connection Manager

```typescript
// SignalR connection lifecycle management
export class SignalRConnectionManager {
  private connections: Map<string, HubConnection> = new Map()
  private subscriptions: Map<string, Set<string>> = new Map()
  
  async connect(hubName: string): Promise<HubConnection>
  async disconnect(hubName: string): Promise<void>
  async reconnect(hubName: string): Promise<void>
  getConnectionState(hubName: string): HubConnectionState
  isConnected(hubName: string): boolean
  
  // Subscription management
  async subscribe(hubName: string, method: string, callback: Function): Promise<void>
  async unsubscribe(hubName: string, method: string): Promise<void>
  
  // Error handling
  onConnectionError(hubName: string, error: Error): void
  onReconnecting(hubName: string): void
  onReconnected(hubName: string): void
}
```

### 5.3 Real-time Store Integration

```typescript
// Zustand store with SignalR integration
export interface RealTimeStore {
  // Connection state
  connections: Record<string, {
    state: HubConnectionState
    lastConnected: Date | null
    retryCount: number
    error: string | null
  }>
  
  // Real-time data
  liveMarketData: Record<string, LiveCoinData>
  livePortfolio: LivePortfolioData | null
  activeAlerts: LiveAlert[]
  
  // Actions
  connectToHub: (hubName: string) => Promise<void>
  disconnectFromHub: (hubName: string) => Promise<void>
  updateLivePrice: (symbol: string, data: LiveCoinData) => void
  updatePortfolio: (data: LivePortfolioData) => void
  addAlert: (alert: LiveAlert) => void
  removeAlert: (alertId: string) => void
  
  // Subscription management
  subscribeToCoins: (symbols: string[]) => Promise<void>
  unsubscribeFromCoins: (symbols: string[]) => Promise<void>
  subscribeToPortfolio: () => Promise<void>
  subscribeToAlerts: () => Promise<void>
}
```

## 6. Backend SignalR Hub Implementation

### 6.1 Market Data Hub

```csharp
[Authorize]
public class MarketDataHub : Hub
{
    private readonly IMarketDataService _marketDataService;
    private readonly ILogger<MarketDataHub> _logger;
    
    public async Task SubscribeToCoins(string[] symbols)
    {
        foreach (var symbol in symbols)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"coin_{symbol}");
        }
        _logger.LogInformation($"User {Context.UserIdentifier} subscribed to coins: {string.Join(", ", symbols)}");
    }
    
    public async Task UnsubscribeFromCoins(string[] symbols)
    {
        foreach (var symbol in symbols)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"coin_{symbol}");
        }
    }
    
    public async Task SubscribeToMarketStats()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "market_stats");
    }
    
    public async Task SubscribeToTrendingCoins()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "trending_coins");
    }
    
    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation($"Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }
    
    public override async Task OnDisconnectedAsync(Exception exception)
    {
        _logger.LogInformation($"Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
```

### 6.2 Background Price Monitoring Service

```csharp
public class PriceMonitoringService : BackgroundService
{
    private readonly IHubContext<MarketDataHub> _marketDataHub;
    private readonly IHubContext<AlertsHub> _alertsHub;
    private readonly IMarketDataService _marketDataService;
    private readonly IAlertService _alertService;
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Fetch latest market data
                var marketData = await _marketDataService.GetLatestMarketDataAsync();
                
                // Broadcast price updates
                await BroadcastPriceUpdates(marketData);
                
                // Check and trigger alerts
                await CheckAndTriggerAlerts(marketData);
                
                // Wait for next update cycle
                await Task.Delay(1000, stoppingToken); // 1 second intervals
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in price monitoring service");
                await Task.Delay(5000, stoppingToken); // Wait 5 seconds on error
            }
        }
    }
    
    private async Task BroadcastPriceUpdates(IEnumerable<CoinData> marketData)
    {
        foreach (var coin in marketData)
        {
            await _marketDataHub.Clients.Group($"coin_{coin.Symbol}")
                .SendAsync("onPriceUpdate", new
                {
                    symbol = coin.Symbol,
                    price = coin.Price,
                    change24h = coin.Change24h,
                    volume24h = coin.Volume24h,
                    timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                });
        }
    }
}
```

## 7. Data Models

### 7.1 Real-time Data Types

```typescript
// Live market data interfaces
export interface LiveCoinData {
  symbol: string
  price: number
  change24h: number
  changePercent24h: number
  volume24h: number
  marketCap: number
  lastUpdated: number
}

export interface LiveMarketStats {
  totalMarketCap: number
  totalVolume24h: number
  btcDominance: number
  activeCryptocurrencies: number
  marketCapChange24h: number
  lastUpdated: number
}

export interface LivePortfolioData {
  totalValue: number
  totalChange24h: number
  totalChangePercent24h: number
  holdings: LiveHolding[]
  lastUpdated: number
}

export interface LiveHolding {
  coinId: string
  symbol: string
  amount: number
  currentPrice: number
  value: number
  change24h: number
  changePercent24h: number
}

export interface LiveAlert {
  id: string
  coinId: string
  symbol: string
  alertType: 'above' | 'below' | 'change'
  targetPrice?: number
  changePercentage?: number
  isActive: boolean
  triggeredAt?: number
  createdAt: number
}
```

### 7.2 Connection State Types

```typescript
// SignalR connection state management
export interface ConnectionState {
  hubName: string
  state: 'Disconnected' | 'Connecting' | 'Connected' | 'Disconnecting' | 'Reconnecting'
  connectionId?: string
  lastConnected?: Date
  lastDisconnected?: Date
  retryCount: number
  error?: string
  subscriptions: string[]
}

export interface SignalRMetrics {
  totalConnections: number
  activeSubscriptions: number
  messagesReceived: number
  messagesSent: number
  reconnectionAttempts: number
  averageLatency: number
  lastMessageTimestamp: number
}
```

## 8. Performance Optimization

### 8.1 Message Throttling and Batching

```typescript
// Throttle high-frequency updates
export class MessageThrottler {
  private throttleMap: Map<string, {
    lastUpdate: number
    pendingData: any
    timeoutId?: NodeJS.Timeout
  }> = new Map()
  
  throttle(key: string, data: any, intervalMs: number = 100): void {
    const existing = this.throttleMap.get(key)
    const now = Date.now()
    
    if (!existing || now - existing.lastUpdate >= intervalMs) {
      // Send immediately
      this.sendUpdate(key, data)
      this.throttleMap.set(key, { lastUpdate: now, pendingData: null })
    } else {
      // Queue for later
      if (existing.timeoutId) {
        clearTimeout(existing.timeoutId)
      }
      
      existing.pendingData = data
      existing.timeoutId = setTimeout(() => {
        this.sendUpdate(key, existing.pendingData)
        this.throttleMap.set(key, { lastUpdate: Date.now(), pendingData: null })
      }, intervalMs - (now - existing.lastUpdate))
    }
  }
}
```

### 8.2 Connection Pooling and Management

```typescript
// Efficient connection management
export class ConnectionPool {
  private maxConnections: number = 5
  private activeConnections: Map<string, HubConnection> = new Map()
  private connectionQueue: Array<{
    hubName: string
    priority: number
    resolve: Function
    reject: Function
  }> = []
  
  async getConnection(hubName: string, priority: number = 0): Promise<HubConnection> {
    if (this.activeConnections.has(hubName)) {
      return this.activeConnections.get(hubName)!
    }
    
    if (this.activeConnections.size >= this.maxConnections) {
      return new Promise((resolve, reject) => {
        this.connectionQueue.push({ hubName, priority, resolve, reject })
        this.connectionQueue.sort((a, b) => b.priority - a.priority)
      })
    }
    
    return this.createConnection(hubName)
  }
}
```

## 9. Error Handling and Resilience

### 9.1 Automatic Reconnection Strategy

```typescript
// Robust reconnection logic
export class ReconnectionManager {
  private reconnectionStrategies = {
    exponentialBackoff: (attempt: number) => Math.min(1000 * Math.pow(2, attempt), 30000),
    linearBackoff: (attempt: number) => Math.min(1000 * attempt, 30000),
    fixedInterval: () => 5000
  }
  
  async handleReconnection(
    connection: HubConnection,
    strategy: keyof typeof this.reconnectionStrategies = 'exponentialBackoff',
    maxAttempts: number = 10
  ): Promise<void> {
    let attempt = 0
    
    while (attempt < maxAttempts) {
      try {
        await connection.start()
        console.log('Reconnection successful')
        return
      } catch (error) {
        attempt++
        const delay = this.reconnectionStrategies[strategy](attempt)
        console.log(`Reconnection attempt ${attempt} failed, retrying in ${delay}ms`)
        await new Promise(resolve => setTimeout(resolve, delay))
      }
    }
    
    throw new Error(`Failed to reconnect after ${maxAttempts} attempts`)
  }
}
```

### 9.2 Fallback Mechanisms

```typescript
// WebSocket fallback to Server-Sent Events
export class FallbackManager {
  private fallbackTransports = [
    HttpTransportType.WebSockets,
    HttpTransportType.ServerSentEvents,
    HttpTransportType.LongPolling
  ]
  
  async connectWithFallback(hubUrl: string): Promise<HubConnection> {
    for (const transport of this.fallbackTransports) {
      try {
        const connection = new HubConnectionBuilder()
          .withUrl(hubUrl, { transport })
          .build()
        
        await connection.start()
        console.log(`Connected using ${HttpTransportType[transport]}`)
        return connection
      } catch (error) {
        console.warn(`Failed to connect with ${HttpTransportType[transport]}, trying next transport`)
      }
    }
    
    throw new Error('All transport methods failed')
  }
}
```