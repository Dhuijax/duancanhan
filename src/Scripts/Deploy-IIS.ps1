# OKX Cosmos IIS Deployment Script
# This script deploys the OKX Cosmos application to IIS

param(
    [Parameter(Mandatory=$false)]
    [string]$SiteName = "OKXCosmos",
    
    [Parameter(Mandatory=$false)]
    [string]$ApiSiteName = "OKXCosmosAPI",
    
    [Parameter(Mandatory=$false)]
    [string]$FrontendPort = "80",
    
    [Parameter(Mandatory=$false)]
    [string]$ApiPort = "8080",
    
    [Parameter(Mandatory=$false)]
    [string]$DeployPath = "C:\inetpub\wwwroot\OKXCosmos",
    
    [Parameter(Mandatory=$false)]
    [string]$ApiDeployPath = "C:\inetpub\wwwroot\OKXCosmosAPI"
)

Write-Host "Starting OKX Cosmos IIS Deployment..." -ForegroundColor Green

# Check if running as administrator
if (-NOT ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")) {
    Write-Error "This script must be run as Administrator. Exiting..."
    exit 1
}

# Import WebAdministration module
Import-Module WebAdministration -ErrorAction SilentlyContinue
if (-not (Get-Module WebAdministration)) {
    Write-Error "IIS WebAdministration module not available. Please install IIS and ASP.NET Core Hosting Bundle."
    exit 1
}

try {
    # Build the solution
    Write-Host "Building the solution..." -ForegroundColor Yellow
    Set-Location -Path (Split-Path $PSScriptRoot -Parent)
    
    dotnet clean
    dotnet restore
    dotnet build --configuration Release
    
    if ($LASTEXITCODE -ne 0) {
        throw "Build failed"
    }
    
    # Publish Frontend
    Write-Host "Publishing Frontend..." -ForegroundColor Yellow
    dotnet publish "src\Frontend\OKX.Cosmos.Frontend.csproj" -c Release -o "publish\Frontend" --no-build
    
    # Publish API
    Write-Host "Publishing API..." -ForegroundColor Yellow
    dotnet publish "src\Api\OKX.Cosmos.Api.csproj" -c Release -o "publish\Api" --no-build
    
    # Create deployment directories
    Write-Host "Creating deployment directories..." -ForegroundColor Yellow
    if (Test-Path $DeployPath) {
        Remove-Item $DeployPath -Recurse -Force
    }
    New-Item -ItemType Directory -Path $DeployPath -Force | Out-Null
    
    if (Test-Path $ApiDeployPath) {
        Remove-Item $ApiDeployPath -Recurse -Force
    }
    New-Item -ItemType Directory -Path $ApiDeployPath -Force | Out-Null
    
    # Copy published files
    Write-Host "Copying published files..." -ForegroundColor Yellow
    Copy-Item "publish\Frontend\*" -Destination $DeployPath -Recurse -Force
    Copy-Item "publish\Api\*" -Destination $ApiDeployPath -Recurse -Force
    
    # Create logs directories
    New-Item -ItemType Directory -Path "$DeployPath\logs" -Force | Out-Null
    New-Item -ItemType Directory -Path "$ApiDeployPath\logs" -Force | Out-Null
    
    # Set permissions
    Write-Host "Setting permissions..." -ForegroundColor Yellow
    $acl = Get-Acl $DeployPath
    $accessRule = New-Object System.Security.AccessControl.FileSystemAccessRule("IIS_IUSRS", "FullControl", "ContainerInherit,ObjectInherit", "None", "Allow")
    $acl.SetAccessRule($accessRule)
    Set-Acl $DeployPath $acl
    
    $acl = Get-Acl $ApiDeployPath
    $acl.SetAccessRule($accessRule)
    Set-Acl $ApiDeployPath $acl
    
    # Remove existing sites if they exist
    Write-Host "Configuring IIS sites..." -ForegroundColor Yellow
    if (Get-Website -Name $SiteName -ErrorAction SilentlyContinue) {
        Remove-Website -Name $SiteName
    }
    if (Get-Website -Name $ApiSiteName -ErrorAction SilentlyContinue) {
        Remove-Website -Name $ApiSiteName
    }
    
    # Create application pools
    if (Get-IISAppPool -Name $SiteName -ErrorAction SilentlyContinue) {
        Remove-IISAppPool -Name $SiteName -Confirm:$false
    }
    New-IISAppPool -Name $SiteName -Force
    Set-ItemProperty -Path "IIS:\AppPools\$SiteName" -Name processModel.identityType -Value ApplicationPoolIdentity
    Set-ItemProperty -Path "IIS:\AppPools\$SiteName" -Name managedRuntimeVersion -Value ""
    
    if (Get-IISAppPool -Name $ApiSiteName -ErrorAction SilentlyContinue) {
        Remove-IISAppPool -Name $ApiSiteName -Confirm:$false
    }
    New-IISAppPool -Name $ApiSiteName -Force
    Set-ItemProperty -Path "IIS:\AppPools\$ApiSiteName" -Name processModel.identityType -Value ApplicationPoolIdentity
    Set-ItemProperty -Path "IIS:\AppPools\$ApiSiteName" -Name managedRuntimeVersion -Value ""
    
    # Create websites
    New-Website -Name $SiteName -Port $FrontendPort -PhysicalPath $DeployPath -ApplicationPool $SiteName
    New-Website -Name $ApiSiteName -Port $ApiPort -PhysicalPath $ApiDeployPath -ApplicationPool $ApiSiteName
    
    # Start application pools and websites
    Start-IISAppPool -Name $SiteName
    Start-IISAppPool -Name $ApiSiteName
    Start-Website -Name $SiteName
    Start-Website -Name $ApiSiteName
    
    Write-Host "Deployment completed successfully!" -ForegroundColor Green
    Write-Host "Frontend URL: http://localhost:$FrontendPort" -ForegroundColor Cyan
    Write-Host "API URL: http://localhost:$ApiPort" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Yellow
    Write-Host "1. Update connection strings in appsettings.json files"
    Write-Host "2. Configure OKX API credentials"
    Write-Host "3. Run database initialization script"
    Write-Host "4. Start the Worker Service"
    
} catch {
    Write-Error "Deployment failed: $($_.Exception.Message)"
    exit 1
}

Write-Host "Deployment script completed." -ForegroundColor Green