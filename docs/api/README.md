# API Documentation

## 🌐 OKX Cosmos REST API

The OKX Cosmos API provides programmatic access to market data, trading functionality, and account management.

### Base URL
```
Production: https://api.okxcosmos.com
Development: http://localhost:5000
```

### Authentication
All authenticated endpoints require a JWT Bearer token in the Authorization header:
```
Authorization: Bearer <your-jwt-token>
```

## 📋 API Overview

### Endpoints Summary

| Category | Endpoint | Description |
|----------|----------|-------------|
| **Authentication** | `/api/auth/*` | User authentication and authorization |
| **Market Data** | `/api/marketdata/*` | Real-time and historical market data |
| **Trading** | `/api/trading/*` | Order management and trading operations |
| **User** | `/api/user/*` | User profile and preferences |
| **Watchlist** | `/api/watchlist/*` | User watchlist management |

## 🔐 Authentication Endpoints

### POST /api/auth/login
Authenticate user and receive JWT tokens.

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "securePassword123"
}
```

**Response:**
```json
{
  "success": true,
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresIn": 3600,
    "user": {
      "id": "123",
      "email": "user@example.com",
      "name": "John Doe"
    }
  }
}
```

### POST /api/auth/register
Register a new user account.

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "securePassword123",
  "name": "John Doe"
}
```

### POST /api/auth/refresh
Refresh access token using refresh token.

**Request Body:**
```json
{
  "refreshToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
}
```

### POST /api/auth/logout
Logout user and invalidate tokens.

## 📊 Market Data Endpoints

### GET /api/marketdata
Get list of all available markets.

**Query Parameters:**
- `page` (optional): Page number (default: 1)
- `limit` (optional): Items per page (default: 50)
- `search` (optional): Search by symbol or name

**Response:**
```json
{
  "success": true,
  "data": {
    "markets": [
      {
        "id": "BTC-USDT",
        "symbol": "BTCUSDT",
        "baseAsset": "BTC",
        "quoteAsset": "USDT",
        "price": "45000.00",
        "change24h": "2.5",
        "volume24h": "1234567.89",
        "high24h": "46000.00",
        "low24h": "44000.00"
      }
    ],
    "pagination": {
      "page": 1,
      "limit": 50,
      "total": 150,
      "totalPages": 3
    }
  }
}
```

### GET /api/marketdata/{symbol}
Get detailed market data for a specific symbol.

**Path Parameters:**
- `symbol`: Trading pair symbol (e.g., "BTCUSDT")

**Response:**
```json
{
  "success": true,
  "data": {
    "symbol": "BTCUSDT",
    "price": "45000.00",
    "change24h": "2.5",
    "volume24h": "1234567.89",
    "high24h": "46000.00",
    "low24h": "44000.00",
    "bid": "44999.50",
    "ask": "45000.50",
    "lastUpdate": "2024-01-15T10:30:00Z"
  }
}
```

### GET /api/marketdata/{symbol}/klines
Get candlestick/kline data for a symbol.

**Path Parameters:**
- `symbol`: Trading pair symbol

**Query Parameters:**
- `interval`: Time interval (1m, 5m, 15m, 1h, 4h, 1d)
- `limit`: Number of klines (default: 100, max: 1000)
- `startTime`: Start time (timestamp)
- `endTime`: End time (timestamp)

**Response:**
```json
{
  "success": true,
  "data": [
    {
      "openTime": 1642204800000,
      "open": "44500.00",
      "high": "45200.00",
      "low": "44300.00",
      "close": "45000.00",
      "volume": "123.45",
      "closeTime": 1642208399999,
      "trades": 1234
    }
  ]
}
```

## 💼 Trading Endpoints

### GET /api/trading/orders
Get user's trading orders.

**Query Parameters:**
- `status`: Order status (open, filled, cancelled)
- `symbol`: Filter by symbol
- `page`: Page number
- `limit`: Items per page

**Response:**
```json
{
  "success": true,
  "data": {
    "orders": [
      {
        "id": "order123",
        "symbol": "BTCUSDT",
        "side": "buy",
        "type": "limit",
        "quantity": "0.1",
        "price": "44000.00",
        "status": "open",
        "createdAt": "2024-01-15T10:00:00Z"
      }
    ]
  }
}
```

### POST /api/trading/orders
Create a new trading order.

**Request Body:**
```json
{
  "symbol": "BTCUSDT",
  "side": "buy",
  "type": "limit",
  "quantity": "0.1",
  "price": "44000.00"
}
```

### DELETE /api/trading/orders/{orderId}
Cancel a trading order.

## 👤 User Endpoints

### GET /api/user/profile
Get user profile information.

**Response:**
```json
{
  "success": true,
  "data": {
    "id": "user123",
    "email": "user@example.com",
    "name": "John Doe",
    "avatar": "https://example.com/avatar.jpg",
    "preferences": {
      "theme": "dark",
      "language": "en",
      "timezone": "UTC"
    }
  }
}
```

### PUT /api/user/profile
Update user profile.

### GET /api/user/balance
Get user account balance.

**Response:**
```json
{
  "success": true,
  "data": {
    "balances": [
      {
        "asset": "BTC",
        "free": "1.23456789",
        "locked": "0.1"
      },
      {
        "asset": "USDT",
        "free": "10000.00",
        "locked": "500.00"
      }
    ]
  }
}
```

## 📋 Watchlist Endpoints

### GET /api/watchlist
Get user's watchlist.

### POST /api/watchlist
Add symbol to watchlist.

**Request Body:**
```json
{
  "symbol": "BTCUSDT"
}
```

### DELETE /api/watchlist/{symbol}
Remove symbol from watchlist.

## 🔄 Real-time Data (SignalR)

### Connection
Connect to SignalR hub at `/hubs/marketdata`

### Events

#### Subscribe to Market Data
```javascript
connection.invoke("JoinGroup", "BTCUSDT");
```

#### Receive Price Updates
```javascript
connection.on("PriceUpdate", (data) => {
  console.log("Price update:", data);
});
```

#### Unsubscribe
```javascript
connection.invoke("LeaveGroup", "BTCUSDT");
```

## ❌ Error Handling

### Error Response Format
```json
{
  "success": false,
  "error": "ValidationError",
  "message": "Invalid request parameters",
  "details": {
    "field": "symbol",
    "code": "INVALID_SYMBOL"
  },
  "statusCode": 400
}
```

### Common Error Codes

| Code | Description |
|------|-------------|
| 400 | Bad Request - Invalid parameters |
| 401 | Unauthorized - Invalid or missing token |
| 403 | Forbidden - Insufficient permissions |
| 404 | Not Found - Resource not found |
| 429 | Too Many Requests - Rate limit exceeded |
| 500 | Internal Server Error |

## 🔒 Rate Limiting

- **Public endpoints**: 100 requests per minute
- **Authenticated endpoints**: 1000 requests per minute
- **Trading endpoints**: 10 requests per second

Rate limit headers:
```
X-RateLimit-Limit: 1000
X-RateLimit-Remaining: 999
X-RateLimit-Reset: 1642204800
```

## 📝 API Versioning

Current API version: `v1`

Version is specified in the URL path: `/api/v1/...`

## 🧪 Testing

### Postman Collection
Download our [Postman collection](./postman/OKX-Cosmos-API.postman_collection.json) for easy API testing.

### API Testing Environment
```
Development: http://localhost:5000
Staging: https://staging-api.okxcosmos.com
Production: https://api.okxcosmos.com
```

## 📖 Additional Resources

- [OpenAPI Specification](./openapi.yaml)
- [SDK Documentation](./sdks/README.md)
- [Webhook Documentation](./webhooks/README.md)
- [API Changelog](./CHANGELOG.md)

---

*For more information, visit our [Developer Portal](https://developers.okxcosmos.com)*