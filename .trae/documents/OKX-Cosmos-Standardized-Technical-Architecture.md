# OKX Cosmos - Kiến trúc Kỹ thuật Sau Chuẩn hóa

## 1. Architecture Design

```mermaid
graph TD
    A[User Browser] --> B[Next.js Frontend Application]
    B --> C[ASP.NET Core API]
    C --> D[SQLite Database - Dev]
    C --> E[SQL Server Database - Prod]
    C --> F[SignalR Hub]
    G[Worker.Ingestion Service] --> C
    G --> D
    G --> E
    H[OKX API] --> G
    I[JWT Authentication] --> C
    J[BCrypt Password Hashing] --> I

    subgraph "Frontend Layer"
        B
        K[Generated TypeScript Client]
        L[SWR Data Fetching]
        M[Zustand State Management]
    end

    subgraph "Backend Layer"
        C
        F
        G
        I
        J
    end

    subgraph "Data Layer"
        D
        E
        N[Entity Framework Core]
        O[Unified Migrations]
    end

    subgraph "External Services"
        H
    end

    subgraph "Testing Layer"
        P[Integration Tests]
        Q[xUnit Test Framework]
        R[In-Memory Database]
    end

    B --> K
    K --> L
    L --> M
    C --> N
    N --> O
    P --> Q
    Q --> R
```

## 2. Technology Description

### Frontend Stack

* **Framework**: Next.js 15 với App Router

* **UI Library**: React 19 với TypeScript 5

* **Styling**: Tailwind CSS 4

* **UI Components**: Radix UI primitives

* **State Management**: Zustand

* **Data Fetching**: SWR với generated TypeScript client

* **Real-time**: SignalR client

* **Charts**: Recharts

* **Icons**: Lucide React

### Backend Stack

* **Framework**: ASP.NET Core 8.0

* **ORM**: Entity Framework Core 9.0

* **Database**: SQLite (development), SQL Server (production)

* **Authentication**: JWT Bearer với BCrypt password hashing

* **Real-time**: SignalR

* **API Documentation**: Swagger/OpenAPI với NSwag

* **Logging**: Serilog

* **Background Services**: Hosted Services

### Development Tools

* **API Client Generation**: NSwag

* **Testing**: xUnit với Integration Tests

* **Database Migrations**: EF Core Migrations

* **Code Quality**: ESLint, TypeScript strict mode

## 3. Route Definitions

| Route              | Purpose                                  | Authentication Required |
| ------------------ | ---------------------------------------- | ----------------------- |
| `/`                | Home page với market overview            | No                      |
| `/auth/login`      | User authentication                      | No                      |
| `/auth/register`   | User registration                        | No                      |
| `/markets`         | Market listing với search và filter      | No                      |
| `/market/[symbol]` | Chi tiết market với charts và order book | No                      |
| `/watchlist`       | User watchlist management                | Yes                     |
| `/portfolio`       | Portfolio tracking và management         | Yes                     |
| `/alerts`          | Price alerts management                  | Yes                     |
| `/profile`         | User profile và settings                 | Yes                     |

## 4. API Definitions

### 4.1 Authentication APIs

**User Registration**

```
POST /api/auth/register
```

Request:

| Param Name | Param Type | Required | Description                                 |
| ---------- | ---------- | -------- | ------------------------------------------- |
| username   | string     | true     | Unique username                             |
| email      | string     | true     | Valid email address                         |
| password   | string     | true     | Password (min 8 chars, complexity required) |
| firstName  | string     | false    | User's first name                           |
| lastName   | string     | false    | User's last name                            |

Response:

| Param Name   | Param Type | Description                     |
| ------------ | ---------- | ------------------------------- |
| accessToken  | string     | JWT access token                |
| refreshToken | string     | Refresh token for token renewal |
| expiresAt    | DateTime   | Access token expiration time    |
| user         | UserDto    | User information                |

Example Request:

```json
{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "SecurePass123!",
  "firstName": "John",
  "lastName": "Doe"
}
```

Example Response:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "def50200e8f4c1a2b3d4e5f6...",
  "expiresAt": "2024-12-01T15:30:00Z",
  "user": {
    "userId": 1,
    "username": "johndoe",
    "email": "john@example.com",
    "firstName": "John",
    "lastName": "Doe",
    "isEmailVerified": false,
    "createdAt": "2024-12-01T14:30:00Z"
  }
}
```

**User Login**

```
POST /api/auth/login
```

Request:

| Param Name      | Param Type | Required | Description         |
| --------------- | ---------- | -------- | ------------------- |
| usernameOrEmail | string     | true     | Username hoặc email |
| password        | string     | true     | User password       |

**Token Refresh**

```
POST /api/auth/refresh
```

Request:

| Param Name   | Param Type | Required | Description         |
| ------------ | ---------- | -------- | ------------------- |
| refreshToken | string     | true     | Valid refresh token |

**Token Revocation**

```
POST /api/auth/revoke
```

Request:

| Param Name   | Param Type | Required | Description             |
| ------------ | ---------- | -------- | ----------------------- |
| refreshToken | string     | true     | Refresh token to revoke |

### 4.2 Market Data APIs

**Get All Markets**

```
GET /api/markets
```

Query Parameters:

| Param Name | Param Type | Required | Description                                |
| ---------- | ---------- | -------- | ------------------------------------------ |
| search     | string     | false    | Search by symbol or name                   |
| sortBy     | string     | false    | Sort field (symbol, price, volume, change) |
| sortOrder  | string     | false    | Sort order (asc, desc)                     |
| pageNumber | int        | false    | Page number (default: 1)                   |
| pageSize   | int        | false    | Page size (default: 50, max: 100)          |

Response:

```json
{
  "data": [
    {
      "marketId": 1,
      "symbol": "BTC-USDT",
      "baseCurrency": "BTC",
      "quoteCurrency": "USDT",
      "lastPrice": 45000.00,
      "priceChange24h": 1200.50,
      "priceChangePercent24h": 2.75,
      "volume24h": 1250000.00,
      "high24h": 46000.00,
      "low24h": 43500.00,
      "isInWatchlist": false
    }
  ],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 50,
  "totalPages": 3,
  "hasNextPage": true
}
```

**Get Market Details**

```
GET /api/markets/{symbol}
```

Path Parameters:

| Param Name | Param Type | Required | Description                    |
| ---------- | ---------- | -------- | ------------------------------ |
| symbol     | string     | true     | Market symbol (e.g., BTC-USDT) |

**Get Market Candles**

```
GET /api/markets/{symbol}/candles
```

Query Parameters:

| Param Name | Param Type | Required | Description                                |
| ---------- | ---------- | -------- | ------------------------------------------ |
| timeframe  | string     | true     | Timeframe (1m, 5m, 15m, 1h, 4h, 1d)        |
| limit      | int        | false    | Number of candles (default: 100, max: 500) |
| before     | DateTime   | false    | Get candles before this time               |

### 4.3 User Data APIs

**Get Watchlist**

```
GET /api/watchlist
Authorization: Bearer {token}
```

**Add to Watchlist**

```
POST /api/watchlist
Authorization: Bearer {token}
```

Request:

| Param Name | Param Type | Required | Description          |
| ---------- | ---------- | -------- | -------------------- |
| symbol     | string     | true     | Market symbol to add |

**Remove from Watchlist**

```
DELETE /api/watchlist/{symbol}
Authorization: Bearer {token}
```

**Get Portfolio**

```
GET /api/portfolio
Authorization: Bearer {token}
```

**Add Portfolio Entry**

```
POST /api/portfolio
Authorization: Bearer {token}
```

Request:

| Param Name   | Param Type | Required | Description            |
| ------------ | ---------- | -------- | ---------------------- |
| symbol       | string     | true     | Market symbol          |
| quantity     | decimal    | true     | Quantity held          |
| averagePrice | decimal    | true     | Average purchase price |

### 4.4 Alert APIs

**Get User Alerts**

```
GET /api/alerts
Authorization: Bearer {token}
```

**Create Alert**

```
POST /api/alerts
Authorization: Bearer {token}
```

Request:

| Param Name  | Param Type | Required | Description                         |
| ----------- | ---------- | -------- | ----------------------------------- |
| symbol      | string     | true     | Market symbol                       |
| condition   | string     | true     | Alert condition (above, below)      |
| targetPrice | decimal    | true     | Target price for alert              |
| isActive    | boolean    | false    | Alert active status (default: true) |

## 5. Server Architecture Diagram

```mermaid
graph TD
    A[Client Request] --> B[API Gateway / Load Balancer]
    B --> C[Authentication Middleware]
    C --> D[Authorization Middleware]
    D --> E[Controller Layer]
    E --> F[Service Layer]
    F --> G[Repository Layer]
    G --> H[(Database)]

    subgraph "Cross-Cutting Concerns"
        I[Logging - Serilog]
        J[Caching - Memory Cache]
        K[Error Handling]
        L[Validation]
    end

    subgraph "Background Services"
        M[Market Data Ingestion Worker]
        N[Alert Scanner Service]
        O[Data Cleanup Service]
    end

    subgraph "Real-time Communication"
        P[SignalR Hub]
        Q[Connection Manager]
    end

    F --> I
    F --> J
    E --> K
    E --> L
    M --> F
    N --> F
    O --> G
    E --> P
    P --> Q

    subgraph "External Integrations"
        R[OKX API]
        S[Email Service]
        T[Push Notification Service]
    end

    M --> R
    N --> S
    N --> T
```

## 6. Data Model

### 6.1 Entity Relationship Diagram

```mermaid
erDiagram
    USER ||--o{ REFRESH_TOKEN : has
    USER ||--o{ WATCHLIST : owns
    USER ||--o{ PORTFOLIO : owns
    USER ||--o{ ALERT : creates
    MARKET ||--o{ WATCHLIST : contains
    MARKET ||--o{ PORTFOLIO : tracks
    MARKET ||--o{ ALERT : monitors
    MARKET ||--o{ MARKET_DATA : has
    MARKET ||--o{ CANDLE_DATA : has
    MARKET ||--o{ TRADE_DATA : has

    USER {
        int UserId PK
        string Username UK
        string Email UK
        string PasswordHash
        string FirstName
        string LastName
        boolean IsEmailVerified
        datetime CreatedAt
        datetime LastLoginAt
        boolean IsActive
    }

    REFRESH_TOKEN {
        int RefreshTokenId PK
        string Token UK
        int UserId FK
        datetime ExpiresAt
        datetime CreatedAt
        datetime RevokedAt
        string RevokedByIp
        string ReplacedByToken
        string CreatedByIp
    }

    MARKET {
        int MarketId PK
        string Symbol UK
        string BaseCurrency
        string QuoteCurrency
        string Name
        boolean IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    MARKET_DATA {
        int MarketDataId PK
        int MarketId FK
        decimal LastPrice
        decimal PriceChange24h
        decimal PriceChangePercent24h
        decimal Volume24h
        decimal High24h
        decimal Low24h
        datetime Timestamp
    }

    CANDLE_DATA {
        int CandleDataId PK
        int MarketId FK
        string Timeframe
        decimal OpenPrice
        decimal HighPrice
        decimal LowPrice
        decimal ClosePrice
        decimal Volume
        datetime Timestamp
    }

    WATCHLIST {
        int WatchlistId PK
        int UserId FK
        int MarketId FK
        datetime AddedAt
    }

    PORTFOLIO {
        int PortfolioId PK
        int UserId FK
        int MarketId FK
        decimal Quantity
        decimal AveragePrice
        datetime CreatedAt
        datetime UpdatedAt
    }

    ALERT {
        int AlertId PK
        int UserId FK
        int MarketId FK
        string Condition
        decimal TargetPrice
        boolean IsActive
        boolean IsTriggered
        datetime CreatedAt
        datetime TriggeredAt
    }
```

### 6.2 Data Definition Language

**Users Table**

```sql
-- Create Users table
CREATE TABLE Users (
    UserId INTEGER PRIMARY KEY AUTOINCREMENT,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Email NVARCHAR(255) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    FirstName NVARCHAR(100),
    LastName NVARCHAR(100),
    IsEmailVerified BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    LastLoginAt DATETIME,
    IsActive BIT NOT NULL DEFAULT 1
);

-- Create indexes
CREATE INDEX IX_Users_Email ON Users(Email);
CREATE INDEX IX_Users_Username ON Users(Username);
CREATE INDEX IX_Users_IsActive ON Users(IsActive);
```

**RefreshTokens Table**

```sql
-- Create RefreshTokens table
CREATE TABLE RefreshTokens (
    RefreshTokenId INTEGER PRIMARY KEY AUTOINCREMENT,
    Token NVARCHAR(255) NOT NULL UNIQUE,
    UserId INTEGER NOT NULL,
    ExpiresAt DATETIME NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    RevokedAt DATETIME,
    RevokedByIp NVARCHAR(50),
    ReplacedByToken NVARCHAR(255),
    CreatedByIp NVARCHAR(50) NOT NULL,
    FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_RefreshTokens_UserId ON RefreshTokens(UserId);
CREATE INDEX IX_RefreshTokens_Token ON RefreshTokens(Token);
CREATE INDEX IX_RefreshTokens_ExpiresAt ON RefreshTokens(ExpiresAt);
```

**Markets Table**

```sql
-- Create Markets table
CREATE TABLE Markets (
    MarketId INTEGER PRIMARY KEY AUTOINCREMENT,
    Symbol NVARCHAR(20) NOT NULL UNIQUE,
    BaseCurrency NVARCHAR(10) NOT NULL,
    QuoteCurrency NVARCHAR(10) NOT NULL,
    Name NVARCHAR(100),
    IsActive BIT NOT NULL DEFAULT 1,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Create indexes
CREATE INDEX IX_Markets_Symbol ON Markets(Symbol);
CREATE INDEX IX_Markets_IsActive ON Markets(IsActive);
CREATE INDEX IX_Markets_BaseCurrency ON Markets(BaseCurrency);
CREATE INDEX IX_Markets_QuoteCurrency ON Markets(QuoteCurrency);
```

**MarketData Table**

```sql
-- Create MarketData table
CREATE TABLE MarketData (
    MarketDataId INTEGER PRIMARY KEY AUTOINCREMENT,
    MarketId INTEGER NOT NULL,
    LastPrice DECIMAL(18,8) NOT NULL,
    PriceChange24h DECIMAL(18,8),
    PriceChangePercent24h DECIMAL(8,4),
    Volume24h DECIMAL(18,8),
    High24h DECIMAL(18,8),
    Low24h DECIMAL(18,8),
    Timestamp DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (MarketId) REFERENCES Markets(MarketId) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_MarketData_MarketId ON MarketData(MarketId);
CREATE INDEX IX_MarketData_Timestamp ON MarketData(Timestamp DESC);
```

**CandleData Table**

```sql
-- Create CandleData table
CREATE TABLE CandleData (
    CandleDataId INTEGER PRIMARY KEY AUTOINCREMENT,
    MarketId INTEGER NOT NULL,
    Timeframe NVARCHAR(10) NOT NULL,
    OpenPrice DECIMAL(18,8) NOT NULL,
    HighPrice DECIMAL(18,8) NOT NULL,
    LowPrice DECIMAL(18,8) NOT NULL,
    ClosePrice DECIMAL(18,8) NOT NULL,
    Volume DECIMAL(18,8) NOT NULL,
    Timestamp DATETIME NOT NULL,
    FOREIGN KEY (MarketId) REFERENCES Markets(MarketId) ON DELETE CASCADE
);

-- Create indexes
CREATE UNIQUE INDEX IX_CandleData_MarketId_Timeframe_Timestamp 
ON CandleData(MarketId, Timeframe, Timestamp);
CREATE INDEX IX_CandleData_Timestamp ON CandleData(Timestamp DESC);
```

**Watchlists Table**

```sql
-- Create Watchlists table
CREATE TABLE Watchlists (
    WatchlistId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    MarketId INTEGER NOT NULL,
    AddedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE,
    FOREIGN KEY (MarketId) REFERENCES Markets(MarketId) ON DELETE CASCADE
);

-- Create indexes
CREATE UNIQUE INDEX IX_Watchlists_UserId_MarketId ON Watchlists(UserId, MarketId);
CREATE INDEX IX_Watchlists_UserId ON Watchlists(UserId);
CREATE INDEX IX_Watchlists_MarketId ON Watchlists(MarketId);
```

**Portfolios Table**

```sql
-- Create Portfolios table
CREATE TABLE Portfolios (
    PortfolioId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    MarketId INTEGER NOT NULL,
    Quantity DECIMAL(18,8) NOT NULL,
    AveragePrice DECIMAL(18,8) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE,
    FOREIGN KEY (MarketId) REFERENCES Markets(MarketId) ON DELETE CASCADE
);

-- Create indexes
CREATE UNIQUE INDEX IX_Portfolios_UserId_MarketId ON Portfolios(UserId, MarketId);
CREATE INDEX IX_Portfolios_UserId ON Portfolios(UserId);
```

**Alerts Table**

```sql
-- Create Alerts table
CREATE TABLE Alerts (
    AlertId INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId INTEGER NOT NULL,
    MarketId INTEGER NOT NULL,
    Condition NVARCHAR(10) NOT NULL CHECK (Condition IN ('above', 'below')),
    TargetPrice DECIMAL(18,8) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 1,
    IsTriggered BIT NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    TriggeredAt DATETIME,
    FOREIGN KEY (UserId) REFERENCES Users(UserId) ON DELETE CASCADE,
    FOREIGN KEY (MarketId) REFERENCES Markets(MarketId) ON DELETE CASCADE
);

-- Create indexes
CREATE INDEX IX_Alerts_UserId ON Alerts(UserId);
CREATE INDEX IX_Alerts_MarketId ON Alerts(MarketId);
CREATE INDEX IX_Alerts_IsActive ON Alerts(IsActive);
CREATE INDEX IX_Alerts_IsTriggered ON Alerts(IsTriggered);
```

**Initial Data**

```sql
-- Insert sample markets
INSERT INTO Markets (Symbol, BaseCurrency, QuoteCurrency, Name) VALUES
('BTC-USDT', 'BTC', 'USDT', 'Bitcoin'),
('ETH-USDT', 'ETH', 'USDT', 'Ethereum'),
('BNB-USDT', 'BNB', 'USDT', 'Binance Coin'),
('ADA-USDT', 'ADA', 'USDT', 'Cardano'),
('SOL-USDT', 'SOL', 'USDT', 'Solana'),
('XRP-USDT', 'XRP', 'USDT', 'Ripple'),
('DOT-USDT', 'DOT', 'USDT', 'Polkadot'),
('AVAX-USDT', 'AVAX', 'USDT', 'Avalanche'),
('MATIC-USDT', 'MATIC', 'USDT', 'Polygon'),
('LINK-USDT', 'LINK', 'USDT', 'Chainlink');

-- Insert sample market data
INSERT INTO MarketData (MarketId, LastPrice, PriceChange24h, PriceChangePercent24h, Volume24h, High24h, Low24h) VALUES
(1, 45000.00, 1200.50, 2.75, 1250000.00, 46000.00, 43500.00),
(2, 3200.00, -85.30, -2.59, 850000.00, 3350.00, 3150.00),
(3, 320.50, 12.80, 4.16, 450000.00, 335.00, 310.00),
(4, 0.85, 0.05, 6.25, 125000.00, 0.92, 0.78, 0.82),
(5, 95.50, -3.20, -3.24, 380000.00, 102.00, 92.00),
(6, 0.62, 0.02, 3.33, 220000.00, 0.65, 0.58),
(7, 28.50, 1.50, 5.56, 180000.00, 30.00, 26.80),
(8, 42.30, -1.80, -4.08, 160000.00, 45.50, 40.20),
(9, 1.25, 0.08, 6.84, 95000.00, 1.35, 1.18),
(10, 18.75, 0.95, 5.34, 140000.00, 19.80, 17.50);
```

## 7. Security Implementation

### 7.1 Authentication Flow

1. User registers/logs in với credentials
2. Server validates và hash password bằng BCrypt
3. Generate JWT access token (15 minutes) và refresh token (7 days)
4. Store refresh token trong database với expiration tracking
5. Client sử dụng access token cho API calls
6. Khi access token expires, client sử dụng refresh token để lấy tokens mới
7. Refresh token rotation: old token bị revoke khi generate new token

### 7.2 Authorization Levels

* **Public**: Market data, authentication endpoints

* **Authenticated**: Watchlist, portfolio, alerts, user profile

* **Admin**: System management, user management (future)

### 7.3 Security Best Practices

* Password complexity requirements

* Rate limiting cho authentication endpoints

* HTTPS enforcement

* CORS configuration

* SQL injection prevention qua EF Core

* XSS protection qua proper encoding

* JWT token validation với proper claims

## 8. Performance Optimization

### 8.1 Caching Strategy

* **Memory Cache**: Market data (30 seconds), user sessions

* **Database Indexing**: Optimized queries cho frequent operations

* **SignalR**: Real-time updates thay vì polling

### 8.2 Database Optimization

* Connection pooling

* Async operations

* Proper indexing strategy

* Query optimization với EF Core

### 8.3 Frontend Optimization

* SWR caching và revalidation

* Component memoization

* Code splitting

* Image optimization

## 9. Monitoring và Logging

### 9.1 Logging Strategy

* **Serilog**: Structured logging với multiple sinks

* **Log Levels**: Debug, Information, Warning, Error, Critical

* **Log Retention**: 7 days local, longer term cho production

### 9.2 Metrics Tracking

* API response times

* Database query performance

* Authentication success/failure rates

* Real-time connection counts

* Error rates và patterns

### 9.3 Health Checks

* Database connectivity

* External API availability

* Memory usage

* Disk space

* SignalR hub status

## 10. Deployment Architecture

### 10.1 Development Environment

* SQLite database

* Local file logging

* Development CORS settings

* Detailed error messages

### 10.2 Production Environment

* SQL Server/PostgreSQL database

* Centralized logging

* Production CORS settings

* Generic error messages

* Load balancing ready

* Health check endpoints

### 10.3 CI/CD Pipeline

* Automated testing

* Database migration scripts

* Environment-specific configurations

* Blue-green deployment support

* Rollback capabilities

