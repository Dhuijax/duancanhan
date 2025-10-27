# DeFi Data Platform Logic Implementation Proposal
_(Backend + Frontend Logic — No UI Design)_

## 1. Scope & Objective
- Build core logic for a DeFi analytics site similar to **CoinGecko / DeFiLlama**.
- Focus on **data ingestion → normalization → storage → API → real-time streaming → FE hooks/state**.
- **Exclude UI design** (already handled separately).

---

## 2. Core Data Domains & Features
- **Assets/Tokens**: Metadata, prices, OHLCV, volume, market cap.
- **Protocols / TVL**: Historical TVL by protocol & chain.
- **Pools (optional)**: TVL, volume, fees, APR/APY.
- **Chains Overview**: Aggregated market metrics.
- **Aggregated Metrics**: Dominance, top movers, trending.
- **Search, Filter, Sort, Categories**.
- **Watchlist (optional, Auth)**.

---

## 3. Architecture Overview

### 3.1 Ingestion Layer
- Background worker fetching data from **multiple providers**.
- Adapter pattern: `ISourceAdapter → FetchRaw → Normalize → DTO`.
- **Retry, Backoff, Idempotent writes**.
- Schedule:
  - Prices: 10–60s.
  - OHLCV: 1m/5m/1h/1d.
  - TVL: 3–5m per protocol.

### 3.2 Database Schema (SQL Server / SQLite)

Tables:

Assets(Id, Slug, Symbol, Name, CategoryId, IsStable, ...)
AssetContracts(Id, AssetId, ChainId, Address, Decimals)
Chains(Id, Name, Slug, ExplorerUrl)
Protocols(Id, Name, Slug, CategoryId, Website, ...)
Pools(Id, ProtocolId, ChainId, Address, PoolType, BaseTokenId, QuoteTokenId)
MarketPrices(Id, AssetId, Provider, Price, Volume24h, MarketCap, FDV, Ts)
Ohlcv(Id, AssetId, Timeframe, O, H, L, C, V, Ts)
TvlSnapshots(Id, ProtocolId, ChainId, TvlUsd, Ts)
PoolStats(Id, PoolId, TvlUsd, Volume24h, Fees24h, Apr, Ts)
Categories(Id, Name, Slug, Type[asset/protocol])
Users / Watchlists(UserId, AssetId?, ProtocolId?, CreatedAt)

Indexes on `(AssetId, Ts)`, `(ProtocolId, ChainId, Ts)`, `(Slug)`.

---

## 3.3 REST APIs (ASP.NET Core 8)

GET /api/assets
GET /api/assets/{slug}
GET /api/assets/{slug}/price
GET /api/assets/{slug}/ohlcv
GET /api/assets/top-movers

GET /api/protocols
GET /api/protocols/{slug}
GET /api/protocols/{slug}/tvl
GET /api/chains/tvl

GET /api/search?query=
GET /api/categories

(Authenticated)
GET /api/user/watchlist
POST /api/user/watchlist
DELETE /api/user/watchlist/{id}

**Pagination, ETag, Rate Limiting, Uniform Response Wrapper** (per project rules).

---

## 3.4 Real-time Streaming (SignalR)

- Hub: `/hubs/marketdata`
- Groups: `market_{symbol}`, `tvl_{protocol}`, `pool_{id}`
- Only broadcast on **change threshold (e.g., >0.3%)** to reduce noise.

---

## 4. Frontend Logic (Next.js 15 + React 19 + SWR + Zustand)

### 4.1 Structure

src/lib/api.ts → unified fetcher
src/stores/authStore.ts → token, login/logout
src/stores/watchlist.ts → ids, optimistic actions
src/stores/prefs.ts → currency/timeframe/theme

src/hooks/useAssets.ts
src/hooks/useAsset.ts
src/hooks/useAssetPrice.ts
src/hooks/useProtocols.ts
src/hooks/useTvl.ts
src/hooks/useSearch.ts
src/hooks/useRealtime.ts → SignalR subscription wrapper

### 4.2 Data Strategy
- Listing pages → **ISR (30–60s) + SWR revalidate**.
- Detail pages → **SSR first render + SignalR live + SWR mutate**.
- Watchlist actions → **Optimistic with rollback**.

---

## 5. Security & Observability
- JWT auth, RBAC (admin endpoints).
- Request validation + CORS whitelist.
- Serilog logging; Prometheus metrics.
- Rate limiting (IP/JWT).
- Alert when provider fails > N mins.

---

## 6. Milestones

| Milestone | Deliverables | Est. |
|-----------|--------------|------|
| **M1 — Assets & Prices** | DB schema, /assets APIs, FE listing & detail logic | 1–1.5w |
| **M2 — Protocols & TVL** | /protocols + /search APIs, TVL charts, SignalR | 1–1.5w |
| **M3 — Pools + Watchlist** | /pools APIs, optimistic watchlist, realtime | 1w |
| **M4 — Stabilize & Document** | Tests, metrics, docs, dashboards | 0.5–1w |

---

## 7. Checklist Summary

[ ] Migrations (Assets / Chains / Categories)
[ ] Ingestion Worker w/2 Providers
[ ] API Groups (Assets / Protocols / Search / Watchlist)
[ ] SignalR Hub + Publish Thresholds
[ ] FE SWR Hooks + Zustand Stores
[ ] ISR/SSR Strategy Implemented
[ ] ETag / Pagination / Rate Limit
[ ] Logging + Metrics + Alerts
[ ] Swagger + API Docs
