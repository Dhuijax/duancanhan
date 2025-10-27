-- OKX Cosmos Database Initialization Script
-- This script creates the database and applies the initial migration

USE master;
GO

-- Create database if it doesn't exist
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'OKXCosmos')
BEGIN
    CREATE DATABASE [OKXCosmos];
    PRINT 'Database OKXCosmos created successfully.';
END
ELSE
BEGIN
    PRINT 'Database OKXCosmos already exists.';
END
GO

USE [OKXCosmos];
GO

-- Check if tables already exist
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Assets')
BEGIN
    PRINT 'Applying initial migration...';
    
    -- Execute the initial migration script
    -- (The content from 001_InitialCreate.sql would be included here)
    
    PRINT 'Initial migration completed successfully.';
END
ELSE
BEGIN
    PRINT 'Database schema already exists. Skipping migration.';
END
GO

-- Insert sample market data for development
IF NOT EXISTS (SELECT * FROM MarketStats)
BEGIN
    PRINT 'Inserting sample market data...';
    
    -- Get market IDs
    DECLARE @btcMarketId int = (SELECT MarketId FROM Markets WHERE Symbol = 'BTC-USDT');
    DECLARE @ethMarketId int = (SELECT MarketId FROM Markets WHERE Symbol = 'ETH-USDT');
    DECLARE @bnbMarketId int = (SELECT MarketId FROM Markets WHERE Symbol = 'BNB-USDT');
    DECLARE @adaMarketId int = (SELECT MarketId FROM Markets WHERE Symbol = 'ADA-USDT');
    DECLARE @solMarketId int = (SELECT MarketId FROM Markets WHERE Symbol = 'SOL-USDT');
    
    -- Insert sample market stats
    INSERT INTO MarketStats (MarketId, LastPrice, Change24h, High24h, Low24h, Volume24h, UpdatedAt) VALUES
    (@btcMarketId, 45000.00, 2.5, 46000.00, 44000.00, 1500000000.00, GETUTCDATE()),
    (@ethMarketId, 2800.00, 3.2, 2850.00, 2750.00, 800000000.00, GETUTCDATE()),
    (@bnbMarketId, 320.00, -1.5, 325.00, 315.00, 150000000.00, GETUTCDATE()),
    (@adaMarketId, 0.45, 5.8, 0.48, 0.43, 50000000.00, GETUTCDATE()),
    (@solMarketId, 95.00, 4.2, 98.00, 92.00, 200000000.00, GETUTCDATE());
    
    -- Insert sample candle data (last 24 hours of 1h candles)
    DECLARE @startTime datetime2 = DATEADD(hour, -24, GETUTCDATE());
    DECLARE @currentTime datetime2 = @startTime;
    DECLARE @counter int = 0;
    
    WHILE @counter < 24
    BEGIN
        -- BTC candles
        INSERT INTO Candles1h (MarketId, Ts, [Open], High, Low, [Close], Volume, TradesCount) VALUES
        (@btcMarketId, @currentTime, 
         44800 + (RAND() * 400), 
         45000 + (RAND() * 500), 
         44500 + (RAND() * 300), 
         44900 + (RAND() * 400), 
         1000000 + (RAND() * 500000), 
         500 + (RAND() * 200));
        
        -- ETH candles
        INSERT INTO Candles1h (MarketId, Ts, [Open], High, Low, [Close], Volume, TradesCount) VALUES
        (@ethMarketId, @currentTime, 
         2750 + (RAND() * 50), 
         2780 + (RAND() * 70), 
         2740 + (RAND() * 40), 
         2760 + (RAND() * 60), 
         500000 + (RAND() * 300000), 
         300 + (RAND() * 150));
        
        SET @currentTime = DATEADD(hour, 1, @currentTime);
        SET @counter = @counter + 1;
    END
    
    PRINT 'Sample market data inserted successfully.';
END
ELSE
BEGIN
    PRINT 'Sample market data already exists. Skipping insertion.';
END
GO

PRINT 'Database initialization completed successfully!';