# OKX Cosmos Test Runner Script
# This script runs all tests in the OKX Cosmos test suite

param(
    [string]$Configuration = "Debug",
    [string]$Filter = "",
    [switch]$Coverage = $false,
    [switch]$Verbose = $false
)

Write-Host "🚀 OKX Cosmos Test Runner" -ForegroundColor Cyan
Write-Host "=========================" -ForegroundColor Cyan

# Set the working directory to the test project
$TestProjectPath = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $TestProjectPath

Write-Host "📁 Test Project Path: $TestProjectPath" -ForegroundColor Yellow

# Build the test project
Write-Host "🔨 Building test project..." -ForegroundColor Green
dotnet build --configuration $Configuration --no-restore

if ($LASTEXITCODE -ne 0) {
    Write-Host "❌ Build failed!" -ForegroundColor Red
    exit 1
}

Write-Host "✅ Build successful!" -ForegroundColor Green

# Prepare test command
$TestCommand = "dotnet test --configuration $Configuration --no-build"

if ($Filter) {
    $TestCommand += " --filter `"$Filter`""
    Write-Host "🔍 Running tests with filter: $Filter" -ForegroundColor Yellow
}

if ($Verbose) {
    $TestCommand += " --verbosity detailed"
}

if ($Coverage) {
    Write-Host "📊 Running tests with coverage..." -ForegroundColor Yellow
    $TestCommand += " --collect:`"XPlat Code Coverage`""
}

Write-Host "🧪 Running tests..." -ForegroundColor Green
Write-Host "Command: $TestCommand" -ForegroundColor Gray

# Run tests
Invoke-Expression $TestCommand

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ All tests passed!" -ForegroundColor Green
    
    if ($Coverage) {
        Write-Host "📊 Coverage report generated in TestResults folder" -ForegroundColor Yellow
    }
} else {
    Write-Host "❌ Some tests failed!" -ForegroundColor Red
    exit 1
}

Write-Host "🎉 Test run completed!" -ForegroundColor Cyan