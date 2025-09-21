# Run Playwright MCP Server
# This script launches the Mikeys.Playwright.Mcp server which controls a Chrome browser via CDP

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $scriptPath "Mikeys.Playwright.Mcp"

Write-Host "Starting Mikeys Playwright MCP Server..." -ForegroundColor Green
Write-Host "Project path: $projectPath" -ForegroundColor Yellow

# Check if the project exists
if (-not (Test-Path $projectPath)) {
    Write-Host "Error: Project path not found at $projectPath" -ForegroundColor Red
    exit 1
}

# Change to project directory
Push-Location $projectPath

try {
    # Check if dotnet is installed
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Host "Error: .NET SDK is not installed" -ForegroundColor Red
        exit 1
    }

    # Build the project first
    Write-Host "Building the project..." -ForegroundColor Cyan
    dotnet build --configuration Release

    if ($LASTEXITCODE -ne 0) {
        Write-Host "Error: Build failed" -ForegroundColor Red
        exit 1
    }

    # Run the MCP server
    Write-Host "Starting MCP server..." -ForegroundColor Cyan
    Write-Host "The browser will open in visible mode and stay open after the server stops." -ForegroundColor Yellow
    Write-Host "CDP endpoint will be saved to: $env:TEMP\mikeys-playwright-mcp_cdp_endpoint.txt" -ForegroundColor Yellow
    Write-Host "Press Ctrl+C to stop the server" -ForegroundColor Magenta

    dotnet run --configuration Release
}
finally {
    Pop-Location
}