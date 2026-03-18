# AdRedis Setup Script for Windows (PowerShell)
# This script handles all installation details and build verification

param(
    [switch]$Clean = $false,
    [string]$Configuration = "Release"
)

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AdRedis Setup Script for Windows" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Check if .NET SDK is installed
Write-Host "Checking for .NET 10 SDK..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version
if ($null -eq $dotnetVersion) {
    Write-Host "ERROR: .NET SDK not found!" -ForegroundColor Red
    Write-Host "Please install .NET 10 SDK from: https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Red
    exit 1
}

Write-Host ".NET version: $dotnetVersion" -ForegroundColor Green
Write-Host ""

# Check if we need .NET 10
if (-not $dotnetVersion.StartsWith("10.")) {
    Write-Host "WARNING: Found .NET $dotnetVersion, but .NET 10 is recommended" -ForegroundColor Yellow
    Write-Host "         You may still be able to build if .NET 10 is also installed" -ForegroundColor Yellow
    Write-Host ""
}

# Clean previous builds if requested
if ($Clean) {
    Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
    dotnet clean -c $Configuration -v minimal
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ERROR: Clean failed!" -ForegroundColor Red
        exit 1
    }
    Write-Host "Clean completed successfully." -ForegroundColor Green
    Write-Host ""
}

# Restore NuGet packages
Write-Host "Restoring NuGet packages..." -ForegroundColor Yellow
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Package restore failed!" -ForegroundColor Red
    exit 1
}
Write-Host "Packages restored successfully." -ForegroundColor Green
Write-Host ""

# Build the solution
Write-Host "Building AdRedis solution in $Configuration mode..." -ForegroundColor Yellow
dotnet build -c $Configuration --no-restore -v minimal
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Build failed!" -ForegroundColor Red
    exit 1
}
Write-Host "Build completed successfully." -ForegroundColor Green
Write-Host ""

# Verify build output
Write-Host "Verifying build outputs..." -ForegroundColor Yellow
$serverOutput = ".\AdRedis.Server\bin\$Configuration\net10.0\AdRedis.Server.dll"
$clientOutput = ".\AdRedis.Client\bin\$Configuration\net10.0\AdRedis.Client.dll"

if (Test-Path $serverOutput) {
    Write-Host "? Server build verified: $serverOutput" -ForegroundColor Green
} else {
    Write-Host "? Server build not found!" -ForegroundColor Red
    exit 1
}

if (Test-Path $clientOutput) {
    Write-Host "? Client build verified: $clientOutput" -ForegroundColor Green
} else {
    Write-Host "? Client build not found!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Setup completed successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Cyan
Write-Host "1. Start the server (in Terminal 1):" -ForegroundColor Cyan
Write-Host "   dotnet run --project AdRedis.Server -c $Configuration" -ForegroundColor White
Write-Host ""
Write-Host "2. Start the client (in Terminal 2):" -ForegroundColor Cyan
Write-Host "   dotnet run --project AdRedis.Client -c $Configuration" -ForegroundColor White
Write-Host ""
Write-Host "Or use the run.ps1 script to start both automatically:" -ForegroundColor Cyan
Write-Host "   .\run.ps1" -ForegroundColor White
Write-Host ""
