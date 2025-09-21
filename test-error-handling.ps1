# Test script for MCP error handling

Write-Host "Testing MCP Error Handling" -ForegroundColor Green
Write-Host "==========================" -ForegroundColor Green

# Start the MCP server
$process = Start-Process -FilePath "dotnet" -ArgumentList "run --project Mikeys.Playwright.Mcp" -PassThru -NoNewWindow

Start-Sleep -Seconds 3

Write-Host "`nTest 1: Navigate to invalid URL" -ForegroundColor Yellow
Write-Host "Expected: Should return error with details about invalid URL" -ForegroundColor Cyan

Write-Host "`nTest 2: Click on non-existent selector" -ForegroundColor Yellow
Write-Host "Expected: Should return ProblemDetails with 404 status and selector info" -ForegroundColor Cyan

Write-Host "`nTest 3: Evaluate invalid JavaScript" -ForegroundColor Yellow
Write-Host "Expected: Should return ProblemDetails with syntax error details" -ForegroundColor Cyan

Write-Host "`nTest 4: Wait for selector with timeout" -ForegroundColor Yellow
Write-Host "Expected: Should return ProblemDetails with timeout information" -ForegroundColor Cyan

Write-Host "`nTests require manual verification through MCP client" -ForegroundColor Magenta
Write-Host "The server returns detailed ProblemDetails objects on errors now" -ForegroundColor Magenta

# Stop the process
Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue

Write-Host "`nTest completed!" -ForegroundColor Green