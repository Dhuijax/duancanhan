# OKX Cosmos - CoinGecko Clone Technical Architecture

## 1. Architecture Design

```mermaid
graph TD
    A[User Browser] --> B[Next.js 15 Frontend]
    B --> C[ASP.NET Core API]
    B --> D[SignalR Hub]
    C --> E[Entity Framework Core]
    C --> F[External APIs]
    E --> G[SQLite/SQL Server Database]
    
    subgraph "Frontend Layer"
        B
        H[Zustand Store]
        I[SWR Cache]
        J[Radix UI Components]
    end
    
    subgraph "Backend Layer"
        C
        D
        K[Background Services]
        L[Data Ingestion Worker]
    end
    
    subgraph "Data Layer"
        G
        M[Redis Cache]
    end
    
    subgraph "External Services"
        F
        N[CoinGecko API]
        O[CoinMarketCap API]
        P[DeFiPulse API]
        Q[News APIs]
    end
    
    B --> H
    B --> I
    B --> J
    C --> M
    L --> N
    L --> O
    L --> P
    L --> Q
```

## 2. Technology Description

**Frontend:**
- Next.js@15 với App Router cho server-side rendering và optimal performance
- React@19 với latest features và concurrent rendering
- TypeScript@5 cho type safety và developer experience
- Tailwind CSS@4 cho utility-first styling và design consistency
- Radix UI + Shadcn/ui cho accessible và customizable components
- Zustand cho lightweight state management
- SWR cho data fetching, caching và real-time synchronization
- Recharts cho interactive charts và data visualization
- Lucide React cho consistent icon system

**Backend:**
- ASP.NET Core@8 API đã có sẵn trong dự án OKX Cosmos
- Entity Framework Core@9 cho database operations
- SignalR cho real-time data streaming
- Background services cho data ingestion và processing

**Database & Caching:**
- SQLite (development) / SQL Server (production)
- Redis cho caching và session management

## 3. Route Definitions

| Route | Purpose |
|-------|---------|
| / | Trang chủ với market overview và trending coins |
| /coins | Bảng xếp hạng cryptocurrency với filtering |
| /coins/[id] | Chi tiết coin với charts và thông tin đầy đủ |
| /portfolio | Quản lý danh mục đầu tư cá nhân |
| /watchlist | Danh sách theo dõi coin yêu thích |
| /defi | DeFi protocols tracking và analytics |
| /nft | NFT market overview và collections |
| /exchanges | Exchange rankings và comparison |
| /news | Tin tức crypto và market analysis |
| /dashboard | User dashboard và account settings |
| /login | Đăng nhập với multiple providers |
| /register | Đăng ký tài khoản mới |
| /api/auth/[...nextauth] | NextAuth.js authentication endpoints |

## 4. API Definitions

### 4.1 Core API

**Market Data APIs**

```
GET /api/coins
```
Request:
| Param Name | Param Type | isRequired | Description |
|------------|------------|------------|-------------|
| page | number | false | Page number for pagination (default: 1) |
| limit | number | false | Items per page (default: 100) |
| category | string | false | Filter by category (defi, nft, etc.) |
| sort | string | false | Sort field (market_cap, price, volume) |
| order | string | false | Sort order (asc, desc) |

Response:
| Param Name | Param Type | Description |
|------------|------------|-------------|
| data | Coin[] | Array of cryptocurrency data |
| pagination | PaginationInfo | Pagination metadata |
| total | number | Total number of coins |

```
GET /api/coins/{id}
```
Request:
| Param Name | Param Type | isRequired | Description |
|------------|------------|------------|-------------|
| id | string | true | Coin identifier (bitcoin, ethereum) |
| include_market_data | boolean | false | Include detailed market data |

Response:
| Param Name | Param Type | Description |
|------------|------------|-------------|
| id | string | Coin identifier |
| name | string | Coin name |
| symbol | string | Coin symbol |
| current_price | number | Current price in USD |
| market_cap | number | Market capitalization |
| price_change_24h | number | 24h price change percentage |
| chart_data | ChartPoint[] | Historical price data |

**Portfolio APIs**

```
POST /api/portfolio/holdings
```
Request:
| Param Name | Param Type | isRequired | Description |
|------------|------------|------------|-------------|
| coin_id | string | true | Coin identifier |
| quantity | number | true | Amount of coins held |
| purchase_price | number | true | Average purchase price |
| purchase_date | string | false | Purchase date (ISO format) |

Response:
| Param Name | Param Type | Description |
|------------|------------|-------------|
| id | string | Holding identifier |
| success | boolean | Operation success status |
| message | string | Response message |

```
GET /api/portfolio/performance
```
Response:
| Param Name | Param Type | Description |
|------------|------------|-------------|
| total_value | number | Current portfolio value |
| total_cost | number | Total investment cost |
| profit_loss | number | Unrealized P&L |
| profit_loss_percentage | number | P&L percentage |
| holdings | PortfolioHolding[] | Individual holdings performance |

**Watchlist APIs**

```
POST /api/watchlist
```
Request:
| Param Name | Param Type | isRequired | Description |
|------------|------------|------------|-------------|
| coin_id | string | true | Coin identifier to add |
| notes | string | false | Personal notes about the coin |

```
GET /api/watchlist
```
Response:
| Param Name | Param Type | Description |
|------------|------------|-------------|
| watchlist | WatchlistItem[] | User's watchlist items |
| count | number | Total items in watchlist |

**Real-time Data (SignalR)**

```
HubConnection: /hubs/marketdata
```
Events:
- `PriceUpdate`: Real-time price updates
- `MarketStatsUpdate`: Global market statistics
- `TrendingCoinsUpdate`: Trending coins changes

## 5. Server Architecture Diagram

```mermaid
graph TD
    A[Next.js Frontend] --> B[API Gateway/Load Balancer]
    B --> C[ASP.NET Core Controllers]
    
    C --> D[Authentication Service]
    C --> E[Market Data Service]
    C --> F[Portfolio Service]
    C --> G[Watchlist Service]
    C --> H[News Service]
    
    D --> I[JWT Token Service]
    E --> J[External API Service]
    F --> K[Portfolio Repository]
    G --> L[Watchlist Repository]
    H --> M[News Repository]
    
    J --> N[CoinGecko API]
    J --> O[CoinMarketCap API]
    
    K --> P[(Database)]
    L --> P
    M --> P
    I --> Q[(Redis Cache)]
    
    R[Background Worker] --> J
    R --> P
    
    S[SignalR Hub] --> T[Real-time Service]
    T --> P
    T --> Q
    
    subgraph "Presentation Layer"
        A
        B
    end
    
    subgraph "API Layer"
        C
    end
    
    subgraph "Business Logic Layer"
        D
        E
        F
        G
        H
    end
    
    subgraph "Data Access Layer"
        I
        J
        K
        L
        M
    end
    
    subgraph "External Services"
        N
        O
    end
    
    subgraph "Infrastructure"
        P
        Q
        R
        S
        T
    end
```

## 6. Data Model

### 6.1 Data Model Definition

```mermaid
erDiagram
    USER ||--o{ PORTFOLIO_HOLDING : owns
    USER ||--o{ WATCHLIST_ITEM : creates
    USER ||--o{ PRICE_ALERT : sets
    USER ||--o{ USER_SESSION : has
    
    COIN ||--o{ PORTFOLIO_HOLDING : tracked_in
    COIN ||--o{ WATCHLIST_ITEM : watched_in
    COIN ||--o{ PRICE_ALERT : alerts_for
    COIN ||--o{ PRICE_HISTORY : has_history
    COIN ||--o{ COIN_NEWS : featured_in
    
    NEWS_ARTICLE ||--o{ COIN_NEWS : mentions
    
    USER {
        uuid id PK
        string email UK
        string password_hash
        string name
        string avatar_url
        boolean is_premium
        datetime created_at
        datetime updated_at
    }
    
    COIN {
        string id PK
        string name
        string symbol
        string image_url
        decimal current_price
        bigint market_cap
        bigint total_volume
        decimal price_change_24h
        decimal price_change_percentage_24h
        int market_cap_rank
        datetime last_updated
    }
    
    PORTFOLIO_HOLDING {
        uuid id PK
        uuid user_id FK
        string coin_id FK
        decimal quantity
        decimal average_cost
        datetime first_purchase_date
        datetime last_updated
    }
    
    WATCHLIST_ITEM {
        uuid id PK
        uuid user_id FK
        string coin_id FK
        string notes
        datetime created_at
    }
    
    PRICE_ALERT {
        uuid id PK
        uuid user_id FK
        string coin_id FK
        decimal target_price
        string condition
        boolean is_active
        datetime created_at
        datetime triggered_at
    }
    
    PRICE_HISTORY {
        uuid id PK
        string coin_id FK
        decimal price
        bigint market_cap
        bigint volume
        datetime timestamp
    }
    
    NEWS_ARTICLE {
        uuid id PK
        string title
        string content
        string source
        string author
        string url
        datetime published_at
        datetime created_at
    }
    
    COIN_NEWS {
        uuid id PK
        string coin_id FK
        uuid news_article_id FK
        decimal relevance_score
    }
    
    USER_SESSION {
        uuid id PK
        uuid user_id FK
        string session_token
        datetime expires_at
        datetime created_at
    }
```

### 6.2 Data Definition Language

**User Table**
```sql
-- Create Users table
CREATE TABLE Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    Email NVARCHAR(255) UNIQUE NOT NULL,
    PasswordHash NVARCHAR(255) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    AvatarUrl NVARCHAR(500),
    IsPremium BIT DEFAULT 0,
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME2 DEFAULT GETUTCDATE()
);

-- Create index
CREATE INDEX IX_Users_Email ON Users(Email);
CREATE INDEX IX_Users_CreatedAt ON Users(CreatedAt DESC);
```

**Coin Table**
```sql
-- Create Coins table
CREATE TABLE Coins (
    Id NVARCHAR(50) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL,
    Symbol NVARCHAR(20) NOT NULL,
    ImageUrl NVARCHAR(500),
    CurrentPrice DECIMAL(18,8),
    MarketCap BIGINT,
    TotalVolume BIGINT,
    PriceChange24h DECIMAL(18,8),
    PriceChangePercentage24h DECIMAL(10,4),
    MarketCapRank INT,
    LastUpdated DATETIME2 DEFAULT GETUTCDATE()
);

-- Create indexes
CREATE INDEX IX_Coins_MarketCapRank ON Coins(MarketCapRank);
CREATE INDEX IX_Coins_Symbol ON Coins(Symbol);
CREATE INDEX IX_Coins_LastUpdated ON Coins(LastUpdated DESC);
```

**Portfolio Holdings Table**
```sql
-- Create PortfolioHoldings table
CREATE TABLE PortfolioHoldings (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    CoinId NVARCHAR(50) NOT NULL,
    Quantity DECIMAL(18,8) NOT NULL,
    AverageCost DECIMAL(18,8) NOT NULL,
    FirstPurchaseDate DATETIME2,
    LastUpdated DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (CoinId) REFERENCES Coins(Id) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_PortfolioHoldings_UserId ON PortfolioHoldings(UserId);
CREATE INDEX IX_PortfolioHoldings_CoinId ON PortfolioHoldings(CoinId);
CREATE UNIQUE INDEX IX_PortfolioHoldings_UserCoin ON PortfolioHoldings(UserId, CoinId);
```

**Watchlist Table**
```sql
-- Create WatchlistItems table
CREATE TABLE WatchlistItems (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId UNIQUEIDENTIFIER NOT NULL,
    CoinId NVARCHAR(50) NOT NULL,
    Notes NVARCHAR(500),
    CreatedAt DATETIME2 DEFAULT GETUTCDATE(),
    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (CoinId) REFERENCES Coins(Id) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_WatchlistItems_UserId ON WatchlistItems(UserId);
CREATE UNIQUE INDEX IX_WatchlistItems_UserCoin ON WatchlistItems(UserId, CoinId);
```

**Price History Table**
```sql
-- Create PriceHistory table
CREATE TABLE PriceHistory (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    CoinId NVARCHAR(50) NOT NULL,
    Price DECIMAL(18,8) NOT NULL,
    MarketCap BIGINT,
    Volume BIGINT,
    Timestamp DATETIME2 NOT NULL,
    FOREIGN KEY (CoinId) REFERENCES Coins(Id) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_PriceHistory_CoinId_Timestamp ON PriceHistory(CoinId, Timestamp DESC);
CREATE INDEX IX_PriceHistory_Timestamp ON PriceHistory(Timestamp DESC);
```

**Initial Data**
```sql
-- Insert sample coins
INSERT INTO Coins (Id, Name, Symbol, MarketCapRank) VALUES
('bitcoin', 'Bitcoin', 'BTC', 1),
('ethereum', 'Ethereum', 'ETH', 2),
('binancecoin', 'BNB', 'BNB', 3),
('solana', 'Solana', 'SOL', 4),
('ripple', 'XRP', 'XRP', 5);

-- Insert sample user
INSERT INTO Users (Email, PasswordHash, Name, IsPremium) VALUES
('demo@okxcosmos.com', 'hashed_password_here', 'Demo User', 0);
```