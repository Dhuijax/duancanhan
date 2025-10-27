# OKX Cosmos Development Setup Script
# This script sets up the development environment for OKX Cosmos

param(
    [Parameter(Mandatory=$false)]
    [switch]$SkipDatabase,
    
    [Parameter(Mandatory=$false)]
    [switch]$SkipBuild,
    
    [Parameter(Mandatory=$false)]
    [string]$DatabaseServer = "(localdb)\mssqllocaldb"
)

Write-Host "Setting up OKX Cosmos Development Environment..." -ForegroundColor Green

# Set location to solution root
Set-Location -Path (Split-Path $PSScriptRoot -Parent)

try {
    # Check prerequisites
    Write-Host "Checking prerequisites..." -ForegroundColor Yellow
    
    # Check .NET SDK
    $dotnetVersion = dotnet --version 2>$null
    if (-not $dotnetVersion) {
        throw ".NET SDK not found. Please install .NET 8.0 SDK or later."
    }
    Write-Host "✓ .NET SDK version: $dotnetVersion" -ForegroundColor Green
    
    # Check SQL Server LocalDB
    if (-not $SkipDatabase) {
        try {
            $sqlcmd = Get-Command sqlcmd -ErrorAction SilentlyContinue
            if (-not $sqlcmd) {
                Write-Warning "sqlcmd not found. Database setup will be skipped."
                $SkipDatabase = $true
            } else {
                Write-Host "✓ SQL Server tools available" -ForegroundColor Green
            }
        } catch {
            Write-Warning "SQL Server tools not available. Database setup will be skipped."
            $SkipDatabase = $true
        }
    }
    
    # Restore NuGet packages
    if (-not $SkipBuild) {
        Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
        dotnet restore
        if ($LASTEXITCODE -ne 0) {
            throw "Package restore failed"
        }
        Write-Host "✓ Packages restored successfully" -ForegroundColor Green
    }
    
    # Build solution
    if (-not $SkipBuild) {
        Write-Host "Building solution..." -ForegroundColor Yellow
        dotnet build --configuration Debug
        if ($LASTEXITCODE -ne 0) {
            throw "Build failed"
        }
        Write-Host "✓ Solution built successfully" -ForegroundColor Green
    }
    
    # Setup database
    if (-not $SkipDatabase) {
        Write-Host "Setting up database..." -ForegroundColor Yellow
        
        # Create database and apply migration
        $initScript = "src\Api\Scripts\InitializeDatabase.sql"
        if (Test-Path $initScript) {
            sqlcmd -S $DatabaseServer -E -i $initScript
            if ($LASTEXITCODE -eq 0) {
                Write-Host "✓ Database initialized successfully" -ForegroundColor Green
            } else {
                Write-Warning "Database initialization failed. You may need to run it manually."
            }
        } else {
            Write-Warning "Database initialization script not found at $initScript"
        }
    }
    
    # Create development configuration files
    Write-Host "Creating development configuration..." -ForegroundColor Yellow
    
    # Copy appsettings templates if they don't exist
    $apiAppSettings = "src\Api\appsettings.Development.json"
    if (-not (Test-Path $apiAppSettings)) {
        $devConfig = @{
            "ConnectionStrings" = @{
                "DefaultConnection" = "Server=$DatabaseServer;Database=OKXCosmos;Trusted_Connection=true;MultipleActiveResultSets=true"
            }
            "OKX" = @{
                "ApiKey" = ""
                "SecretKey" = ""
                "Passphrase" = ""
                "BaseUrl" = "https://www.okx.com"
                "WebSocketUrl" = "wss://ws.okx.com:8443/ws/v5/public"
                "RateLimitPerSecond" = 20
                "MaxRetryAttempts" = 3
                "RequestTimeoutSeconds" = 30
            }
            "Logging" = @{
                "LogLevel" = @{
                    "Default" = "Debug"
                    "Microsoft.AspNetCore" = "Information"
                    "Microsoft.EntityFrameworkCore" = "Information"
                }
            }
        }
        $devConfig | ConvertTo-Json -Depth 10 | Out-File -FilePath $apiAppSettings -Encoding UTF8
        Write-Host "✓ Created $apiAppSettings" -ForegroundColor Green
    }
    
    $workerAppSettings = "src\Worker.Ingestion\appsettings.Development.json"
    if (-not (Test-Path $workerAppSettings)) {
        $workerDevConfig = @{
            "ConnectionStrings" = @{
                "DefaultConnection" = "Server=$DatabaseServer;Database=OKXCosmos;Trusted_Connection=true;MultipleActiveResultSets=true"
            }
            "OKX" = @{
                "ApiKey" = ""
                "SecretKey" = ""
                "Passphrase" = ""
                "BaseUrl" = "https://www.okx.com"
                "WebSocketUrl" = "wss://ws.okx.com:8443/ws/v5/public"
                "RateLimitPerSecond" = 20
                "MaxRetryAttempts" = 3
                "RequestTimeoutSeconds" = 30
                "ReconnectDelaySeconds" = 5
                "MaxReconnectAttempts" = 10
            }
            "DataIngestion" = @{
                "RefreshIntervalMinutes" = 1
                "InitialDataLoadEnabled" = $true
                "CandleDataDays" = 7
                "MaxConcurrentRequests" = 3
                "BatchSize" = 50
            }
            "Logging" = @{
                "LogLevel" = @{
                    "Default" = "Debug"
                    "Microsoft.Hosting.Lifetime" = "Information"
                    "Microsoft.EntityFrameworkCore" = "Information"
                }
            }
        }
        $workerDevConfig | ConvertTo-Json -Depth 10 | Out-File -FilePath $workerAppSettings -Encoding UTF8
        Write-Host "✓ Created $workerAppSettings" -ForegroundColor Green
    }
    
    # Create logs directories
    $logDirs = @("src\Api\logs", "src\Frontend\logs", "src\Worker.Ingestion\logs")
    foreach ($logDir in $logDirs) {
        if (-not (Test-Path $logDir)) {
            New-Item -ItemType Directory -Path $logDir -Force | Out-Null
            Write-Host "✓ Created logs directory: $logDir" -ForegroundColor Green
        }
    }
    
    Write-Host ""
    Write-Host "Development environment setup completed successfully!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Configure OKX API credentials in appsettings.Development.json files"
    Write-Host "2. Run the API: dotnet run --project src\Api"
    Write-Host "3. Run the Frontend: dotnet run --project src\Frontend"
    Write-Host "4. Run the Worker: dotnet run --project src\Worker.Ingestion"
    Write-Host ""
    Write-Host "URLs:" -ForegroundColor Cyan
    Write-Host "Frontend: https://localhost:5000"
    Write-Host "API: https://localhost:5001"
    Write-Host "API Swagger: https://localhost:5001/swagger"
    
} catch {
    Write-Error "Setup failed: $($_.Exception.Message)"
    exit 1
}

Write-Host ""
Write-Host "Development setup completed!" -ForegroundColor Green