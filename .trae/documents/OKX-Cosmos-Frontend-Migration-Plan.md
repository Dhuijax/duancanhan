# OKX Cosmos Frontend Migration Plan
## Từ Blazor Server sang Next.js Frontend

### 📋 Tổng quan Migration

Kế hoạch này mô tả quá trình chuyển đổi từ Blazor Server frontend (legacy) sang Next.js + React frontend hiện đại cho dự án OKX Cosmos. Migration được chia thành 4 giai đoạn chính với timeline và deliverables cụ thể.

---

## 🎯 Phase 1: Next.js Frontend Development Focus
**Timeline: 2-3 tuần**
**Priority: Cao**

### 1.1 Thiết lập Next.js Infrastructure

#### ✅ Đã hoàn thành:
- Next.js 15 project setup với App Router
- TypeScript configuration
- Tailwind CSS integration
- API client generation từ backend
- Basic project structure

#### 🔄 Cần thực hiện:

**Week 1: Core Setup & Architecture**
```bash
# 1. Cài đặt additional dependencies
cd nextjs-frontend
npm install @radix-ui/react-* lucide-react recharts zustand swr
npm install @microsoft/signalr
npm install @hookform/resolvers react-hook-form zod
```

**1.1.1 State Management Setup**
- Tạo Zustand stores cho:
  - Authentication state
  - Market data state  
  - User preferences
  - Real-time data state

**1.1.2 API Integration**
- Implement API client wrapper với error handling
- Setup SWR configuration cho data fetching
- Implement SignalR connection management
- Create custom hooks cho API calls

**1.1.3 Authentication System**
- JWT token management
- Protected routes implementation
- Login/Register pages
- User session persistence

### 1.2 Core Pages Development

**Week 2-3: Essential Pages**

**1.2.1 Layout & Navigation**
```
src/app/
├── layout.tsx           # Root layout với navigation
├── page.tsx            # Homepage
├── login/page.tsx      # Login page
├── register/page.tsx   # Register page
├── markets/
│   ├── page.tsx        # Markets list
│   └── [symbol]/page.tsx # Market detail
├── portfolio/page.tsx  # User portfolio
└── settings/page.tsx   # User settings
```

**1.2.2 Component Library**
```
src/components/
├── ui/                 # Radix UI components
├── layout/
│   ├── header.tsx
│   ├── sidebar.tsx
│   └── footer.tsx
├── market/
│   ├── market-card.tsx
│   ├── price-chart.tsx
│   ├── order-book.tsx
│   └── trade-history.tsx
└── auth/
    ├── login-form.tsx
    └── register-form.tsx
```

### 1.3 Deliverables Phase 1
- ✅ Functional Next.js application với core pages
- ✅ Authentication system hoạt động
- ✅ API integration với backend
- ✅ Responsive design với Tailwind CSS
- ✅ SignalR real-time data connection

---

## 🎨 Phase 2: CSS Themes Migration và Reference
**Timeline: 1 tuần**
**Priority: Trung bình**

### 2.1 Theme Analysis và Extraction

**2.1.1 Audit Blazor CSS Themes**
```
Frontend/wwwroot/css/
├── forest.css          # Analyze color palette, components
├── galaxy.css          # Extract design tokens
├── market-detail.css   # Component-specific styles
└── markets.css         # Layout patterns
```

**2.1.2 Design Token Extraction**
```typescript
// src/styles/themes/forest-theme.ts
export const forestTheme = {
  colors: {
    primary: '#2D5016',
    secondary: '#4A7C59',
    accent: '#8FBC8F',
    background: '#F0F8E8',
    // ... extracted từ forest.css
  },
  spacing: {
    // ... spacing values
  },
  typography: {
    // ... font configurations
  }
}
```

### 2.2 Tailwind CSS Theme Configuration

**2.2.1 Custom Theme Setup**
```javascript
// tailwind.config.js
module.exports = {
  theme: {
    extend: {
      colors: {
        forest: {
          50: '#f0f8e8',
          100: '#d9f0c4',
          // ... color scale từ forest theme
        },
        galaxy: {
          50: '#0a0a0f',
          100: '#1a1a2e',
          // ... color scale từ galaxy theme
        }
      }
    }
  }
}
```

**2.2.2 CSS Variables cho Dynamic Theming**
```css
/* src/styles/globals.css */
:root {
  --theme-primary: theme('colors.forest.600');
  --theme-secondary: theme('colors.forest.400');
}

[data-theme="galaxy"] {
  --theme-primary: theme('colors.galaxy.600');
  --theme-secondary: theme('colors.galaxy.400');
}
```

### 2.3 Component Styling Migration

**2.3.1 Market Components Styling**
- Convert market-detail.css sang Tailwind classes
- Implement responsive design patterns
- Create reusable component variants

**2.3.2 Theme Switcher Implementation**
```typescript
// src/components/theme-switcher.tsx
export function ThemeSwitcher() {
  const [theme, setTheme] = useTheme()
  
  return (
    <Select value={theme} onValueChange={setTheme}>
      <SelectItem value="forest">Forest Theme</SelectItem>
      <SelectItem value="galaxy">Galaxy Theme</SelectItem>
    </Select>
  )
}
```

### 2.4 Deliverables Phase 2
- ✅ Design tokens extracted từ Blazor themes
- ✅ Tailwind CSS configuration với custom themes
- ✅ Theme switcher functionality
- ✅ Component library với theme support
- ✅ CSS migration guide document

---

## 🔧 Phase 3: MarketDataService Logic Implementation
**Timeline: 1-2 tuần**
**Priority: Cao**

### 3.1 Service Logic Analysis

**3.1.1 Blazor Service Audit**
```csharp
// Frontend/Services/MarketDataService.cs analysis
- GetMarketsAsync() -> Mock data patterns
- GetMarketDataAsync() -> Data structure
- GetOrderBookAsync() -> Order book format
- GetRecentTradesAsync() -> Trade data structure
- GetCandleDataAsync() -> OHLCV data generation
```

### 3.2 Next.js Service Implementation

**3.2.1 API Service Layer**
```typescript
// src/lib/services/market-data.service.ts
export class MarketDataService {
  constructor(private apiClient: ApiClient) {}
  
  async getMarkets(): Promise<MarketData[]> {
    // Implementation using real API instead of mock
    return this.apiClient.markets.getMarkets()
  }
  
  async getMarketData(symbol: string): Promise<MarketDataDto> {
    return this.apiClient.markets.getMarket(symbol)
  }
  
  async getOrderBook(symbol: string): Promise<OrderBook> {
    return this.apiClient.markets.getOrderBook(symbol)
  }
  
  async getRecentTrades(symbol: string, limit = 50): Promise<TradeDto[]> {
    return this.apiClient.markets.getTrades(symbol, { limit })
  }
  
  async getCandleData(symbol: string, timeframe: string): Promise<CandleData[]> {
    return this.apiClient.markets.getCandles(symbol, { timeframe })
  }
}
```

**3.2.2 Custom Hooks Implementation**
```typescript
// src/hooks/use-market-data.ts
export function useMarketData(symbol?: string) {
  const { data, error, isLoading } = useSWR(
    symbol ? `/api/markets/${symbol}` : '/api/markets',
    () => symbol ? marketService.getMarketData(symbol) : marketService.getMarkets(),
    {
      refreshInterval: 5000,
      revalidateOnFocus: false
    }
  )
  
  return { data, error, isLoading }
}

// src/hooks/use-real-time-data.ts
export function useRealTimeData(symbol: string) {
  const [connection, setConnection] = useState<HubConnection>()
  const [marketData, setMarketData] = useState<MarketDataDto>()
  
  useEffect(() => {
    // SignalR connection setup
    const newConnection = new HubConnectionBuilder()
      .withUrl('/hubs/marketdata')
      .build()
    
    newConnection.start().then(() => {
      newConnection.invoke('JoinMarketGroup', symbol)
      newConnection.on('MarketDataUpdate', setMarketData)
    })
    
    setConnection(newConnection)
    
    return () => {
      newConnection?.stop()
    }
  }, [symbol])
  
  return marketData
}
```

### 3.3 Data Flow Migration

**3.3.1 State Management Integration**
```typescript
// src/stores/market-store.ts
interface MarketStore {
  markets: MarketData[]
  selectedMarket: MarketDataDto | null
  orderBook: OrderBook | null
  recentTrades: TradeDto[]
  candleData: CandleData[]
  
  // Actions
  setMarkets: (markets: MarketData[]) => void
  selectMarket: (symbol: string) => void
  updateRealTimeData: (data: MarketDataDto) => void
}

export const useMarketStore = create<MarketStore>((set, get) => ({
  markets: [],
  selectedMarket: null,
  orderBook: null,
  recentTrades: [],
  candleData: [],
  
  setMarkets: (markets) => set({ markets }),
  selectMarket: async (symbol) => {
    const marketData = await marketService.getMarketData(symbol)
    const orderBook = await marketService.getOrderBook(symbol)
    const trades = await marketService.getRecentTrades(symbol)
    
    set({
      selectedMarket: marketData,
      orderBook,
      recentTrades: trades
    })
  },
  updateRealTimeData: (data) => set({ selectedMarket: data })
}))
```

### 3.4 Component Integration

**3.4.1 Market Components với Real Data**
```typescript
// src/components/market/market-list.tsx
export function MarketList() {
  const { data: markets, isLoading } = useMarketData()
  
  if (isLoading) return <MarketListSkeleton />
  
  return (
    <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
      {markets?.map(market => (
        <MarketCard key={market.symbol} market={market} />
      ))}
    </div>
  )
}

// src/components/market/market-detail.tsx
export function MarketDetail({ symbol }: { symbol: string }) {
  const { data: marketData } = useMarketData(symbol)
  const realTimeData = useRealTimeData(symbol)
  const { orderBook, recentTrades } = useMarketStore()
  
  const currentData = realTimeData || marketData
  
  return (
    <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
      <div className="lg:col-span-2">
        <PriceChart symbol={symbol} />
      </div>
      <div>
        <OrderBook data={orderBook} />
        <TradeHistory trades={recentTrades} />
      </div>
    </div>
  )
}
```

### 3.5 Deliverables Phase 3
- ✅ MarketDataService logic migrated sang Next.js
- ✅ Custom hooks cho data fetching
- ✅ Real-time data integration với SignalR
- ✅ State management với Zustand
- ✅ Component integration với real API data

---

## 🗑️ Phase 4: Blazor Frontend Retirement Strategy
**Timeline: 1 tuần**
**Priority: Thấp**

### 4.1 Migration Verification

**4.1.1 Feature Parity Check**
```markdown
## Feature Comparison Checklist

### Core Features
- [ ] Market data display
- [ ] Real-time price updates
- [ ] Order book visualization
- [ ] Trade history
- [ ] Price charts
- [ ] User authentication
- [ ] Portfolio management

### UI/UX Features
- [ ] Responsive design
- [ ] Theme switching
- [ ] Dark/Light mode
- [ ] Mobile optimization
- [ ] Accessibility compliance

### Performance
- [ ] Page load times < 2s
- [ ] Real-time data latency < 100ms
- [ ] SEO optimization
- [ ] Bundle size optimization
```

### 4.2 Gradual Retirement Process

**4.2.1 Traffic Migration Strategy**
```nginx
# nginx configuration for gradual migration
upstream blazor_backend {
    server localhost:5000;
}

upstream nextjs_frontend {
    server localhost:3000;
}

server {
    listen 80;
    
    # Route new users to Next.js
    location / {
        if ($cookie_frontend_version = "nextjs") {
            proxy_pass http://nextjs_frontend;
        }
        
        # Default to Blazor for existing users
        proxy_pass http://blazor_backend;
    }
    
    # Force Next.js for specific routes
    location /markets {
        proxy_pass http://nextjs_frontend;
    }
}
```

**4.2.2 Feature Flag Implementation**
```typescript
// src/lib/feature-flags.ts
export const featureFlags = {
  useNextjsFrontend: process.env.NEXT_PUBLIC_USE_NEXTJS === 'true',
  retireBlazor: process.env.NEXT_PUBLIC_RETIRE_BLAZOR === 'true'
}

// Conditional routing
if (featureFlags.useNextjsFrontend) {
  // Redirect to Next.js routes
  router.push('/markets')
} else {
  // Keep using Blazor
  window.location.href = '/blazor/markets'
}
```

### 4.3 Cleanup và Documentation

**4.3.1 Code Cleanup**
```bash
# Remove Blazor-specific files (after verification)
rm -rf src/Frontend/Components/Pages/*
rm -rf src/Frontend/Components/Layout/*

# Keep only essential infrastructure
# - Program.cs (for reference)
# - Services/ (for logic reference)
# - wwwroot/css/ (for theme reference)
```

**4.3.2 Documentation Update**
```markdown
# Update README.md
## Frontend Architecture (Updated)

### Current: Next.js Frontend
- Location: `nextjs-frontend/`
- Technology: Next.js 15 + React 19 + TypeScript
- Styling: Tailwind CSS
- State: Zustand + SWR

### Legacy: Blazor Server (Deprecated)
- Location: `src/Frontend/`
- Status: Retired as of [DATE]
- Migration: See migration-log.md
```

### 4.4 Monitoring và Rollback Plan

**4.4.1 Health Monitoring**
```typescript
// src/lib/monitoring.ts
export function trackMigrationMetrics() {
  // Track user engagement
  analytics.track('frontend_migration', {
    from: 'blazor',
    to: 'nextjs',
    timestamp: Date.now()
  })
  
  // Monitor performance
  performance.mark('nextjs-app-start')
  
  // Error tracking
  window.addEventListener('error', (error) => {
    console.error('Next.js Frontend Error:', error)
    // Send to monitoring service
  })
}
```

**4.4.2 Rollback Strategy**
```bash
# Emergency rollback script
#!/bin/bash
# rollback-to-blazor.sh

echo "Rolling back to Blazor frontend..."

# Update nginx configuration
cp nginx.conf.blazor /etc/nginx/sites-available/okx-cosmos
nginx -s reload

# Update environment variables
export FRONTEND_TYPE=blazor
export NEXTJS_ENABLED=false

echo "Rollback completed. Blazor frontend is now active."
```

### 4.5 Deliverables Phase 4
- ✅ Feature parity verification completed
- ✅ Traffic migration strategy implemented
- ✅ Blazor frontend gracefully retired
- ✅ Documentation updated
- ✅ Monitoring và rollback procedures established

---

## 📊 Timeline Summary

| Phase | Duration | Key Deliverables | Dependencies |
|-------|----------|------------------|--------------|
| **Phase 1** | 2-3 tuần | Next.js app với core features | Backend API stable |
| **Phase 2** | 1 tuần | Theme migration completed | Phase 1 components |
| **Phase 3** | 1-2 tuần | Real data integration | API client ready |
| **Phase 4** | 1 tuần | Blazor retirement | All phases complete |

**Total Timeline: 5-7 tuần**

---

## 🎯 Success Metrics

### Technical Metrics
- **Performance**: Page load < 2s, Bundle size < 500KB
- **Reliability**: 99.9% uptime, Error rate < 0.1%
- **User Experience**: Core Web Vitals scores > 90

### Business Metrics
- **User Adoption**: 95% users migrated to Next.js
- **Development Velocity**: 50% faster feature development
- **Maintenance Cost**: 30% reduction in frontend maintenance

---

## 🚨 Risk Mitigation

### High Risk Items
1. **Data Loss during Migration**
   - Mitigation: Comprehensive backup strategy
   - Rollback: Immediate revert to Blazor

2. **Performance Regression**
   - Mitigation: Performance monitoring
   - Rollback: Feature flags for instant switch

3. **User Experience Disruption**
   - Mitigation: Gradual rollout with A/B testing
   - Rollback: User preference settings

### Contingency Plans
- **Week 1**: If major issues, extend Phase 1 by 1 week
- **Week 3**: If theme migration fails, use default Tailwind themes
- **Week 5**: If real-time data issues, implement polling fallback
- **Week 6**: If retirement blocked, maintain parallel systems

---

## 📝 Next Steps

1. **Immediate (Week 1)**
   - Setup development environment
   - Begin core page development
   - Implement authentication system

2. **Short-term (Week 2-3)**
   - Complete essential pages
   - Integrate with backend APIs
   - Implement real-time features

3. **Medium-term (Week 4-5)**
   - Theme migration và customization
   - Performance optimization
   - User acceptance testing

4. **Long-term (Week 6-7)**
   - Production deployment
   - Blazor retirement
   - Documentation và knowledge transfer

---

*Document created: [Current Date]*
*Last updated: [Current Date]*
*Version: 1.0*