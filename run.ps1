# AdRedis Run Script for Windows (PowerShell)
# Starts both server and client in separate windows

param(
    [string]$Configuration = "Release",
    [int]$Port = 5001,
    [switch]$ServerOnly = $false,
    [switch]$ClientOnly = $false
)

# Validate configuration
if ($Configuration -notin @("Debug", "Release")) {
    Write-Host "ERROR: Configuration must be 'Debug' or 'Release'" -ForegroundColor Red
    exit 1
}

if ($ServerOnly -and $ClientOnly) {
    Write-Host "ERROR: Cannot use both --ServerOnly and --ClientOnly" -ForegroundColor Red
    exit 1
}

Write-Host "========================================"
Write-Host "AdRedis Startup Script for Windows"
Write-Host "========================================"
Write-Host ""
Write-Host "Configuration: $Configuration"
Write-Host "Port: $Port"
Write-Host ""

# Start the server
if (-not $ClientOnly) {
    Write-Host "Starting AdRedis Server on port $Port..." -ForegroundColor Cyan
    Write-Host "Launching new PowerShell window..." -ForegroundColor Yellow
    
    $serverCommand = @"
`$port = $Port
`$config = '$Configuration'
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AdRedis Server" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Starting server..." -ForegroundColor Yellow
Write-Host ""
dotnet run --project AdRedis.Server -c `$config
Write-Host ""
Write-Host "Server stopped. Press Enter to close this window..." -ForegroundColor Yellow
Read-Host
"@

    Start-Process powershell -ArgumentList "-NoExit", "-Command", $serverCommand -WindowStyle Normal
    Write-Host "? Server window opened" -ForegroundColor Green
    
    # Give server time to start
    Start-Sleep -Seconds 2
}

# Start the client
if (-not $ServerOnly) {
    Write-Host "Starting AdRedis Client..." -ForegroundColor Cyan
    Write-Host "Launching new PowerShell window..." -ForegroundColor Yellow
    
    $clientCommand = @"
`$config = '$Configuration'
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AdRedis Client" -ForegroundColor Cyan
Write-Host "========================================"  -ForegroundColor Cyan
Write-Host ""
Write-Host "Connecting to server..." -ForegroundColor Yellow
Write-Host ""
dotnet run --project AdRedis.Client -c `$config
Write-Host ""
Write-Host "Client closed. Press Enter to close this window..." -ForegroundColor Yellow
Read-Host
"@

    Start-Process powershell -ArgumentList "-NoExit", "-Command", $clientCommand -WindowStyle Normal
    Write-Host "? Client window opened" -ForegroundColor Green
}

Write-Host ""
Write-Host "========================================"
Write-Host "Windows opened successfully!"
Write-Host "========================================"
Write-Host ""

if (-not $ServerOnly) {
    Write-Host "QUICK START GUIDE:" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "1. Wait for the server to display 'EventLoopServer started...'" -ForegroundColor White
    Write-Host "2. The client will connect automatically after 2 seconds" -ForegroundColor White
    Write-Host "3. Try these commands:" -ForegroundColor White
    Write-Host "   SET mykey myvalue" -ForegroundColor Gray
    Write-Host "   GET mykey" -ForegroundColor Gray
    Write-Host "   SET counter 42" -ForegroundColor Gray
    Write-Host "   GET counter" -ForegroundColor Gray
    Write-Host "4. Type 'exit' to close the client" -ForegroundColor White
    Write-Host ""
}

Write-Host "Press Ctrl+C in the server window to shut down the server." -ForegroundColor Yellow
Write-Host ""
