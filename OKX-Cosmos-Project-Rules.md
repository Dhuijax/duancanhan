# OKX Cosmos Project Rules

## 📋 Tổng quan dự án

OKX Cosmos là một nền tảng giao dịch tiền điện tử được xây dựng với kiến trúc microservices, bao gồm:
- **Backend API**: ASP.NET Core 8.0 với Entity Framework Core 9.0
- **Frontend**: Next.js 15 với React 19 và TypeScript 5
- **Real-time Communication**: SignalR cho dữ liệu thị trường thời gian thực
- **Database**: SQLite/SQL Server với Entity Framework Core
- **State Management**: Zustand cho frontend
- **Data Fetching**: SWR cho caching và synchronization

## 🏗️ Kiến trúc dự án

```
src/
├── Api/                    # ASP.NET Core Web API
├── Frontend/              # Blazor Server (legacy)
├── Shared/                # Shared libraries và models
├── Worker.Ingestion/      # Background services
└── nextjs-frontend/       # Next.js React frontend
```

## 🛠️ Technology Stack

### Backend (.NET 8.0)
- **Framework**: ASP.NET Core 8.0
- **ORM**: Entity Framework Core 9.0
- **Database**: SQLite (development), SQL Server (production)
- **Authentication**: JWT Bearer tokens
- **Real-time**: SignalR
- **Logging**: Serilog
- **API Documentation**: Swagger/OpenAPI

### Frontend (Next.js 15)
- **Framework**: Next.js 15 với App Router
- **UI Library**: React 19
- **Language**: TypeScript 5
- **Styling**: Tailwind CSS 4
- **UI Components**: Radix UI primitives
- **State Management**: Zustand
- **Data Fetching**: SWR
- **Charts**: Recharts
- **Icons**: Lucide React

## 📁 Quy tắc tổ chức code

### Backend Structure
```
Api/
├── Controllers/           # API controllers
├── Services/             # Business logic services
├── Components/           # Blazor components (legacy)
├── Migrations/           # EF Core migrations
├── Scripts/              # Database scripts
└── wwwroot/             # Static files

Shared/
├── Models/              # Domain models
├── DTOs/                # Data transfer objects
├── Data/                # DbContext và configurations
├── Services/            # Shared services
├── Hubs/                # SignalR hubs
└── Configuration/       # Configuration classes
```

### Frontend Structure
```
nextjs-frontend/
├── src/
│   ├── app/             # App Router pages
│   ├── components/      # React components
│   ├── lib/             # Utilities và configurations
│   ├── hooks/           # Custom React hooks
│   ├── stores/          # Zustand stores
│   ├── types/           # TypeScript type definitions
│   └── styles/          # Global styles
├── public/              # Static assets
└── tests/               # Test files
```

## 🎯 Naming Conventions

### Backend (.NET)
- **Classes**: PascalCase (`MarketDataService`, `UserController`)
- **Methods**: PascalCase (`GetMarketData`, `CreateUser`)
- **Properties**: PascalCase (`UserId`, `MarketPrice`)
- **Variables**: camelCase (`marketData`, `userId`)
- **Constants**: UPPERCASE (`MAX_RETRY_COUNT`)
- **Interfaces**: Prefix với "I" (`IMarketDataService`)
- **DTOs**: Suffix với "Dto" (`UserDto`, `MarketDataDto`)

### Frontend (Next.js/React)
- **Components**: PascalCase (`MarketChart`, `UserProfile`)
- **Files**: kebab-case (`market-chart.tsx`, `user-profile.tsx`)
- **Directories**: kebab-case (`market-data/`, `user-management/`)
- **Variables/Functions**: camelCase (`marketData`, `handleSubmit`)
- **Hooks**: Prefix với "use" (`useMarketData`, `useAuth`)
- **Types/Interfaces**: PascalCase (`User`, `MarketData`)
- **Constants**: UPPERCASE (`API_BASE_URL`)

## 🗄️ Database Rules

### Entity Framework Conventions
- **Entities**: PascalCase singular (`User`, `MarketData`)
- **Table Names**: PascalCase plural (`Users`, `MarketDatas`)
- **Foreign Keys**: `{EntityName}Id` (`UserId`, `MarketDataId`)
- **Navigation Properties**: PascalCase (`User.Watchlists`)

### Migration Rules
```csharp
// Migration naming: YYYYMMDD_DescriptiveName
// Example: 20241201_AddUserWatchlistTable
public partial class AddUserWatchlistTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Migration logic
    }
}
```

### DbContext Configuration
```csharp
public class CosmosDbContext : DbContext
{
    // Use Fluent API trong OnModelCreating
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
        });
    }
}
```

## 🔌 API Design Standards

### Controller Structure
```csharp
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MarketDataController : ControllerBase
{
    private readonly IMarketDataService _marketDataService;
    
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MarketDataDto>>> GetMarketData()
    {
        // Implementation
    }
}
```

### Response Format
```csharp
// Success Response
public class ApiResponse<T>
{
    public bool Success { get; set; } = true;
    public T Data { get; set; }
    public string Message { get; set; }
}

// Error Response
public class ApiErrorResponse
{
    public bool Success { get; set; } = false;
    public string Error { get; set; }
    public string Message { get; set; }
    public int StatusCode { get; set; }
}
```

### HTTP Status Codes
- **200 OK**: Successful GET, PUT, PATCH
- **201 Created**: Successful POST
- **204 No Content**: Successful DELETE
- **400 Bad Request**: Validation errors
- **401 Unauthorized**: Authentication required
- **403 Forbidden**: Insufficient permissions
- **404 Not Found**: Resource not found
- **500 Internal Server Error**: Server errors

## 📡 SignalR Implementation

### Hub Structure
```csharp
[Authorize]
public class MarketDataHub : Hub
{
    public async Task JoinGroup(string symbol)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"market_{symbol}");
    }
    
    public async Task LeaveGroup(string symbol)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"market_{symbol}");
    }
}
```

### Client Connection (Frontend)
```typescript
import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'

const connection = new HubConnectionBuilder()
    .withUrl('/hubs/marketdata', {
        accessTokenFactory: () => getAccessToken()
    })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Information)
    .build()
```

## ⚛️ Frontend Component Guidelines

### Component Structure
```typescript
interface MarketChartProps {
    symbol: string
    timeframe: string
    className?: string
}

export function MarketChart({ symbol, timeframe, className }: MarketChartProps) {
    // Component logic
    return (
        <div className={cn('market-chart', className)}>
            {/* Component JSX */}
        </div>
    )
}
```

### Custom Hooks
```typescript
export function useMarketData(symbol: string) {
    const { data, error, isLoading } = useSWR(
        `/api/marketdata/${symbol}`,
        fetcher,
        {
            refreshInterval: 1000,
            revalidateOnFocus: false
        }
    )
    
    return { data, error, isLoading }
}
```

## 🏪 State Management (Zustand)

### Store Structure
```typescript
interface AuthStore {
    user: User | null
    token: string | null
    isAuthenticated: boolean
    login: (email: string, password: string) => Promise<void>
    logout: () => void
}

export const useAuthStore = create<AuthStore>((set, get) => ({
    user: null,
    token: null,
    isAuthenticated: false,
    
    login: async (email, password) => {
        // Login logic
    },
    
    logout: () => {
        set({ user: null, token: null, isAuthenticated: false })
    }
}))
```

## ⚙️ Configuration Management

### Backend Configuration
```csharp
// appsettings.json structure
{
    "ConnectionStrings": {
        "DefaultConnection": "Data Source=cosmos.db"
    },
    "JwtSettings": {
        "SecretKey": "your-secret-key",
        "Issuer": "OKX.Cosmos.Api",
        "Audience": "OKX.Cosmos.Client",
        "ExpirationMinutes": 60
    },
    "Serilog": {
        "MinimumLevel": "Information"
    }
}
```

### Frontend Environment Variables
```typescript
// .env.local
NEXT_PUBLIC_API_BASE_URL=http://localhost:5000
NEXT_PUBLIC_SIGNALR_HUB_URL=http://localhost:5000/hubs
```

## 🧪 Testing Standards

### Backend Testing
```csharp
[Fact]
public async Task GetMarketData_ShouldReturnMarketData_WhenSymbolExists()
{
    // Arrange
    var symbol = "BTCUSDT";
    
    // Act
    var result = await _marketDataService.GetMarketDataAsync(symbol);
    
    // Assert
    Assert.NotNull(result);
    Assert.Equal(symbol, result.Symbol);
}
```

### Frontend Testing
```typescript
import { render, screen } from '@testing-library/react'
import { MarketChart } from './market-chart'

describe('MarketChart', () => {
    it('should render market chart with symbol', () => {
        render(<MarketChart symbol="BTCUSDT" timeframe="1h" />)
        
        expect(screen.getByText('BTCUSDT')).toBeInTheDocument()
    })
})
```

## 🚀 Deployment Procedures

### Development Environment
```bash
# Backend
cd src/Api
dotnet run

# Frontend
cd src/nextjs-frontend
npm run dev
```

### Production Build
```bash
# Backend
dotnet publish -c Release -o ./publish

# Frontend
npm run build
npm start
```

## 🔒 Security Guidelines

### Authentication & Authorization
- Sử dụng JWT tokens với expiration time hợp lý
- Implement refresh token mechanism
- Validate tất cả input từ client
- Sử dụng HTTPS trong production
- Implement rate limiting cho API endpoints

### Data Protection
```csharp
// Encrypt sensitive data
[DataType(DataType.Password)]
public string Password { get; set; }

// Validate input
[Required]
[EmailAddress]
public string Email { get; set; }
```

## ⚡ Performance Optimization

### Backend Optimization
- Sử dụng async/await cho I/O operations
- Implement caching với IMemoryCache
- Optimize database queries với proper indexing
- Use pagination cho large datasets

### Frontend Optimization
- Implement code splitting với dynamic imports
- Use React.memo() cho expensive components
- Optimize images với Next.js Image component
- Implement proper loading states

## 📊 Code Quality Standards

### Code Review Checklist
- [ ] Code follows naming conventions
- [ ] Proper error handling implemented
- [ ] Unit tests written and passing
- [ ] No hardcoded values
- [ ] Proper logging implemented
- [ ] Security considerations addressed
- [ ] Performance implications considered

### Linting Rules
```json
// .eslintrc.json (Frontend)
{
    "extends": ["next/core-web-vitals"],
    "rules": {
        "prefer-const": "error",
        "no-unused-vars": "error",
        "@typescript-eslint/no-explicit-any": "warn"
    }
}
```

## 🔄 Development Workflow

### Git Workflow
1. **Feature Branch**: `feature/market-data-integration`
2. **Commit Messages**: `feat: add market data real-time updates`
3. **Pull Request**: Include description và testing notes
4. **Code Review**: Minimum 1 reviewer approval
5. **Merge**: Squash and merge to main

### Branch Naming
- `feature/feature-name`: New features
- `bugfix/bug-description`: Bug fixes
- `hotfix/critical-fix`: Critical production fixes
- `refactor/component-name`: Code refactoring

## 📝 Documentation Requirements

### Code Documentation
```csharp
/// <summary>
/// Retrieves market data for the specified symbol
/// </summary>
/// <param name="symbol">The trading symbol (e.g., BTCUSDT)</param>
/// <returns>Market data including price, volume, and timestamp</returns>
public async Task<MarketDataDto> GetMarketDataAsync(string symbol)
```

### API Documentation
- Sử dụng Swagger/OpenAPI cho API documentation
- Include examples trong API responses
- Document all error scenarios
- Provide integration examples

---

## 🎯 Kết luận

Các quy tắc này đảm bảo:
- **Consistency**: Code style nhất quán across team
- **Maintainability**: Code dễ maintain và extend
- **Performance**: Optimal performance cho cả backend và frontend
- **Security**: Best practices cho security
- **Scalability**: Architecture có thể scale theo nhu cầu

Tất cả developers phải tuân thủ các quy tắc này để đảm bảo chất lượng code và hiệu quả làm việc nhóm.