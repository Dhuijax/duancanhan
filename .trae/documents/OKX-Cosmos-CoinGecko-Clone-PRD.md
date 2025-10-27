# OKX Cosmos - CoinGecko Clone Product Requirements Document

## 1. Product Overview

OKX Cosmos là một nền tảng theo dõi thị trường tiền điện tử toàn diện, cung cấp dữ liệu thời gian thực, phân tích chuyên sâu và công cụ quản lý danh mục đầu tư cho cộng đồng crypto.

- Giải quyết nhu cầu theo dõi, phân tích và đầu tư tiền điện tử một cách hiệu quả và chính xác
- Phục vụ các nhà đầu tư cá nhân, trader chuyên nghiệp và những người quan tâm đến thị trường DeFi/NFT
- Mục tiêu trở thành nền tảng hàng đầu tại Việt Nam với hơn 100,000 người dùng hoạt động trong năm đầu

## 2. Core Features

### 2.1 User Roles

| Role | Registration Method | Core Permissions |
|------|---------------------|------------------|
| Guest User | Không cần đăng ký | Xem dữ liệu cơ bản, giá coin, biểu đồ |
| Registered User | Email/Google/Wallet | Tạo watchlist, portfolio tracking, alerts |
| Premium User | Subscription upgrade | Advanced analytics, API access, priority support |
| Admin | Internal invitation | Quản lý content, user management, system monitoring |

### 2.2 Feature Module

Nền tảng OKX Cosmos bao gồm các trang chính sau:

1. **Trang chủ**: Dashboard tổng quan thị trường, trending coins, market stats, Fear & Greed Index
2. **Cryptocurrency Rankings**: Bảng xếp hạng toàn bộ cryptocurrency với filtering và sorting
3. **Coin Detail**: Thông tin chi tiết từng coin với biểu đồ giá, thống kê, tin tức
4. **Portfolio**: Quản lý danh mục đầu tư cá nhân, P&L tracking, performance analytics
5. **Watchlist**: Danh sách theo dõi coin yêu thích với alerts
6. **DeFi Hub**: Tracking DeFi protocols, yield farming, liquidity pools
7. **NFT Overview**: Tổng quan thị trường NFT, top collections, floor prices
8. **Exchange Rankings**: Xếp hạng sàn giao dịch theo volume, trust score
9. **News Center**: Tin tức crypto, market analysis, educational content
10. **User Dashboard**: Quản lý tài khoản, settings, subscription
11. **Login/Register**: Xác thực người dùng với multiple providers

### 2.3 Page Details

| Page Name | Module Name | Feature description |
|-----------|-------------|---------------------|
| Trang chủ | Market Overview | Display global market cap, 24h volume, BTC dominance, trending coins |
| Trang chủ | Featured Coins | Show top gainers/losers, new listings, most visited coins |
| Trang chủ | Fear & Greed Index | Real-time market sentiment indicator with historical data |
| Cryptocurrency Rankings | Coin Table | Sortable table with price, market cap, volume, 24h change, sparkline charts |
| Cryptocurrency Rankings | Filters & Search | Filter by market cap, category, price range; search by name/symbol |
| Cryptocurrency Rankings | Pagination | Efficient loading of 100+ coins per page with infinite scroll |
| Coin Detail | Price Chart | Interactive TradingView charts with multiple timeframes and indicators |
| Coin Detail | Coin Information | Market stats, supply info, links, description, team information |
| Coin Detail | Price Alerts | Set custom price alerts with email/push notifications |
| Coin Detail | Social Sentiment | Twitter mentions, Reddit discussions, developer activity |
| Portfolio | Holdings Management | Add/edit/remove holdings with purchase price and quantity |
| Portfolio | Performance Analytics | P&L calculation, allocation charts, performance vs BTC/ETH |
| Portfolio | Transaction History | Import from exchanges, manual entry, CSV upload |
| Watchlist | Coin Tracking | Add/remove coins to personal watchlist with custom notes |
| Watchlist | Price Alerts | Set multiple alert conditions per coin |
| Watchlist | Quick Actions | Fast buy/sell links to partner exchanges |
| DeFi Hub | Protocol Rankings | Top DeFi protocols by TVL, volume, users |
| DeFi Hub | Yield Farming | Current APY rates, risk assessment, pool information |
| DeFi Hub | DeFi Portfolio | Track DeFi positions across multiple protocols |
| NFT Overview | Collection Rankings | Top NFT collections by volume, floor price, holders |
| NFT Overview | Market Trends | NFT market statistics, trending collections |
| Exchange Rankings | Exchange Comparison | Compare fees, security, supported coins, trading volume |
| Exchange Rankings | Trust Score | Security rating, regulatory compliance, user reviews |
| News Center | Latest News | Curated crypto news with filtering by category and source |
| News Center | Market Analysis | Expert analysis, technical analysis, market predictions |
| User Dashboard | Account Settings | Profile management, notification preferences, API keys |
| User Dashboard | Subscription | Premium features, billing, usage statistics |
| Login/Register | Authentication | Email/password, Google OAuth, MetaMask wallet connect |
| Login/Register | Security | 2FA setup, password recovery, security notifications |

## 3. Core Process

### Guest User Flow
Người dùng khách có thể duyệt trang chủ → xem bảng xếp hạng coin → click vào coin cụ thể để xem chi tiết → đăng ký tài khoản để sử dụng tính năng nâng cao.

### Registered User Flow  
Người dùng đã đăng ký có thể đăng nhập → tạo watchlist → thêm coin vào portfolio → thiết lập alerts → theo dõi performance → đọc tin tức → nâng cấp premium.

### Premium User Flow
Người dùng premium có thể truy cập tất cả tính năng cơ bản → sử dụng advanced analytics → API access → priority support → export data.

```mermaid
graph TD
    A[Trang chủ] --> B[Cryptocurrency Rankings]
    A --> C[DeFi Hub]
    A --> D[NFT Overview]
    A --> E[News Center]
    
    B --> F[Coin Detail]
    F --> G[Add to Watchlist]
    F --> H[Add to Portfolio]
    
    G --> I[Watchlist]
    H --> J[Portfolio]
    
    I --> K[Price Alerts]
    J --> L[Performance Analytics]
    
    A --> M[Login/Register]
    M --> N[User Dashboard]
    N --> O[Account Settings]
    N --> P[Subscription]
    
    C --> Q[Protocol Detail]
    D --> R[Collection Detail]
    E --> S[News Article]
```

## 4. User Interface Design

### 4.1 Design Style

**Color Palette:**
- Primary: #1DB584 (Green) - cho tăng giá
- Secondary: #EA3943 (Red) - cho giảm giá  
- Background: #FFFFFF (Light) / #1A1A1A (Dark)
- Surface: #F8F9FA (Light) / #2D2D2D (Dark)
- Text: #212529 (Light) / #FFFFFF (Dark)
- Accent: #6C5CE7 (Purple) - cho highlights

**Typography:**
- Primary Font: Inter (Clean, modern, excellent readability)
- Font Sizes: 12px (small), 14px (body), 16px (large), 20px (heading), 24px (title)
- Font Weights: 400 (regular), 500 (medium), 600 (semibold), 700 (bold)

**Button Style:**
- Rounded corners (8px border-radius)
- Solid buttons cho primary actions
- Outline buttons cho secondary actions
- Ghost buttons cho tertiary actions
- Hover states với subtle animations

**Layout Style:**
- Card-based design với subtle shadows
- Top navigation với sticky header
- Sidebar navigation cho desktop
- Bottom tab navigation cho mobile
- Grid system với responsive breakpoints

**Icons & Animations:**
- Lucide React icons cho consistency
- Subtle hover animations (0.2s ease)
- Loading skeletons cho better UX
- Micro-interactions cho user feedback

### 4.2 Page Design Overview

| Page Name | Module Name | UI Elements |
|-----------|-------------|-------------|
| Trang chủ | Market Overview | Hero section với gradient background, stats cards với animated counters, trending coins carousel |
| Trang chủ | Featured Coins | Grid layout với coin cards, price change indicators với color coding, sparkline charts |
| Cryptocurrency Rankings | Coin Table | Responsive table với sticky headers, sortable columns, hover effects, mobile card layout |
| Coin Detail | Price Chart | Full-width chart container, timeframe selector tabs, drawing tools sidebar |
| Coin Detail | Coin Information | Two-column layout, info cards với icons, social links với brand colors |
| Portfolio | Holdings | Pie chart visualization, holdings table với editable cells, add position modal |
| Portfolio | Performance | Line charts với multiple datasets, metric cards với trend indicators |
| Watchlist | Coin List | Compact list view, quick action buttons, drag-and-drop reordering |
| DeFi Hub | Protocol Grid | Card grid với protocol logos, APY badges, risk indicators với color coding |
| NFT Overview | Collection Grid | Image-heavy cards, floor price badges, volume indicators |
| News Center | Article List | Timeline layout, category tags, featured article hero section |
| User Dashboard | Settings | Form layouts với grouped sections, toggle switches, progress indicators |

### 4.3 Responsiveness

**Design Approach:** Mobile-first responsive design
- **Mobile (320px-768px):** Single column layout, bottom navigation, swipe gestures
- **Tablet (768px-1024px):** Two-column layout, sidebar navigation, touch-optimized
- **Desktop (1024px+):** Multi-column layout, hover states, keyboard shortcuts

**Touch Optimization:**
- Minimum 44px touch targets
- Swipe gestures cho navigation
- Pull-to-refresh functionality
- Touch-friendly charts và interactions