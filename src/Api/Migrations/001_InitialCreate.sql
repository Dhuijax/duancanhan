-- OKX Cosmos Database Initial Migration
-- Creates all necessary tables for the OKX Cosmos application

-- Create Assets table
CREATE TABLE [Assets] (
    [AssetId] int IDENTITY(1,1) NOT NULL,
    [Symbol] nvarchar(50) NOT NULL,
    [Name] nvarchar(100) NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_Assets] PRIMARY KEY ([AssetId]),
    CONSTRAINT [IX_Assets_Symbol] UNIQUE ([Symbol])
);

-- Create Markets table
CREATE TABLE [Markets] (
    [MarketId] int IDENTITY(1,1) NOT NULL,
    [Exchange] nvarchar(50) NOT NULL DEFAULT 'OKX',
    [BaseAsset] nvarchar(50) NOT NULL,
    [QuoteAsset] nvarchar(50) NOT NULL,
    [Symbol] nvarchar(100) NOT NULL,
    [Status] nvarchar(50) NULL,
    [CreatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_Markets] PRIMARY KEY ([MarketId]),
    CONSTRAINT [IX_Markets_Symbol] UNIQUE ([Symbol]),
    CONSTRAINT [FK_Markets_BaseAsset] FOREIGN KEY ([BaseAsset]) REFERENCES [Assets] ([Symbol]),
    CONSTRAINT [FK_Markets_QuoteAsset] FOREIGN KEY ([QuoteAsset]) REFERENCES [Assets] ([Symbol])
);

-- Create MarketStats table
CREATE TABLE [MarketStats] (
    [MarketId] int NOT NULL,
    [LastPrice] decimal(18,8) NULL,
    [Change24h] decimal(18,8) NULL,
    [High24h] decimal(18,8) NULL,
    [Low24h] decimal(18,8) NULL,
    [Volume24h] decimal(18,8) NULL,
    [UpdatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_MarketStats] PRIMARY KEY ([MarketId]),
    CONSTRAINT [FK_MarketStats_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create Candles1m table
CREATE TABLE [Candles1m] (
    [MarketId] int NOT NULL,
    [Ts] datetime2 NOT NULL,
    [Open] decimal(18,8) NULL,
    [High] decimal(18,8) NULL,
    [Low] decimal(18,8) NULL,
    [Close] decimal(18,8) NULL,
    [Volume] decimal(18,8) NULL,
    [TradesCount] int NULL,
    CONSTRAINT [PK_Candles1m] PRIMARY KEY ([MarketId], [Ts]),
    CONSTRAINT [FK_Candles1m_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create Candles5m table
CREATE TABLE [Candles5m] (
    [MarketId] int NOT NULL,
    [Ts] datetime2 NOT NULL,
    [Open] decimal(18,8) NULL,
    [High] decimal(18,8) NULL,
    [Low] decimal(18,8) NULL,
    [Close] decimal(18,8) NULL,
    [Volume] decimal(18,8) NULL,
    [TradesCount] int NULL,
    CONSTRAINT [PK_Candles5m] PRIMARY KEY ([MarketId], [Ts]),
    CONSTRAINT [FK_Candles5m_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create Candles1h table
CREATE TABLE [Candles1h] (
    [MarketId] int NOT NULL,
    [Ts] datetime2 NOT NULL,
    [Open] decimal(18,8) NULL,
    [High] decimal(18,8) NULL,
    [Low] decimal(18,8) NULL,
    [Close] decimal(18,8) NULL,
    [Volume] decimal(18,8) NULL,
    [TradesCount] int NULL,
    CONSTRAINT [PK_Candles1h] PRIMARY KEY ([MarketId], [Ts]),
    CONSTRAINT [FK_Candles1h_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create Trades table
CREATE TABLE [Trades] (
    [MarketId] int NOT NULL,
    [TradeId] nvarchar(100) NOT NULL,
    [Price] decimal(18,8) NOT NULL,
    [Qty] decimal(18,8) NOT NULL,
    [Side] nvarchar(10) NOT NULL,
    [Ts] datetime2 NOT NULL,
    CONSTRAINT [PK_Trades] PRIMARY KEY ([MarketId], [TradeId]),
    CONSTRAINT [FK_Trades_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create OrderBooks table
CREATE TABLE [OrderBooks] (
    [Symbol] nvarchar(100) NOT NULL,
    [Bids] nvarchar(max) NULL,
    [Asks] nvarchar(max) NULL,
    [UpdatedAt] datetime2 NOT NULL DEFAULT GETUTCDATE(),
    CONSTRAINT [PK_OrderBooks] PRIMARY KEY ([Symbol])
);

-- Create OrderBookSnapshots table
CREATE TABLE [OrderBookSnapshots] (
    [MarketId] int NOT NULL,
    [Ts] datetime2 NOT NULL,
    [Level] int NOT NULL,
    [Bids] nvarchar(max) NULL,
    [Asks] nvarchar(max) NULL,
    CONSTRAINT [PK_OrderBookSnapshots] PRIMARY KEY ([MarketId], [Ts], [Level]),
    CONSTRAINT [FK_OrderBookSnapshots_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create OrderBookDeltas table
CREATE TABLE [OrderBookDeltas] (
    [MarketId] int NOT NULL,
    [Ts] datetime2 NOT NULL,
    [Sequence] bigint NOT NULL,
    [Bids] nvarchar(max) NULL,
    [Asks] nvarchar(max) NULL,
    CONSTRAINT [PK_OrderBookDeltas] PRIMARY KEY ([MarketId], [Ts]),
    CONSTRAINT [FK_OrderBookDeltas_Market] FOREIGN KEY ([MarketId]) REFERENCES [Markets] ([MarketId]) ON DELETE CASCADE
);

-- Create indexes for performance
CREATE INDEX [IX_MarketStats_UpdatedAt] ON [MarketStats] ([UpdatedAt]);
CREATE INDEX [IX_Candles1m_Ts] ON [Candles1m] ([Ts]);
CREATE INDEX [IX_Candles5m_Ts] ON [Candles5m] ([Ts]);
CREATE INDEX [IX_Candles1h_Ts] ON [Candles1h] ([Ts]);
CREATE INDEX [IX_Trades_Ts] ON [Trades] ([Ts]);
CREATE INDEX [IX_OrderBooks_UpdatedAt] ON [OrderBooks] ([UpdatedAt]);
CREATE INDEX [IX_OrderBookSnapshots_Ts] ON [OrderBookSnapshots] ([Ts]);
CREATE INDEX [IX_OrderBookDeltas_Sequence] ON [OrderBookDeltas] ([Sequence]);

-- Insert initial assets
INSERT INTO [Assets] ([Symbol], [Name]) VALUES
('BTC', 'Bitcoin'),
('ETH', 'Ethereum'),
('USDT', 'Tether'),
('BNB', 'Binance Coin'),
('ADA', 'Cardano'),
('XRP', 'Ripple'),
('SOL', 'Solana'),
('DOT', 'Polkadot'),
('DOGE', 'Dogecoin'),
('MATIC', 'Polygon'),
('SHIB', 'Shiba Inu'),
('AVAX', 'Avalanche'),
('LINK', 'Chainlink'),
('UNI', 'Uniswap'),
('ATOM', 'Cosmos'),
('NEAR', 'Near Protocol'),
('USDC', 'USD Coin'),
('LTC', 'Litecoin'),
('BCH', 'Bitcoin Cash'),
('FTT', 'FTX Token');

-- Insert initial markets
INSERT INTO [Markets] ([BaseAsset], [QuoteAsset], [Symbol], [Status]) VALUES
('BTC', 'USDT', 'BTC-USDT', 'active'),
('ETH', 'USDT', 'ETH-USDT', 'active'),
('BNB', 'USDT', 'BNB-USDT', 'active'),
('ADA', 'USDT', 'ADA-USDT', 'active'),
('XRP', 'USDT', 'XRP-USDT', 'active'),
('SOL', 'USDT', 'SOL-USDT', 'active'),
('DOT', 'USDT', 'DOT-USDT', 'active'),
('DOGE', 'USDT', 'DOGE-USDT', 'active'),
('MATIC', 'USDT', 'MATIC-USDT', 'active'),
('SHIB', 'USDT', 'SHIB-USDT', 'active'),
('AVAX', 'USDT', 'AVAX-USDT', 'active'),
('LINK', 'USDT', 'LINK-USDT', 'active'),
('UNI', 'USDT', 'UNI-USDT', 'active'),
('ATOM', 'USDT', 'ATOM-USDT', 'active'),
('NEAR', 'USDT', 'NEAR-USDT', 'active');

PRINT 'OKX Cosmos database schema created successfully!';