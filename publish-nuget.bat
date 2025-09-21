@echo off
echo ========================================
echo Publishing Mikeys.Playwright.Mcp to NuGet
echo ========================================
echo.

REM Check if API key is provided as argument
if "%~1"=="" (
    echo Please provide your NuGet API key
    echo Usage: publish-nuget.bat YOUR_API_KEY
    echo.
    echo To get an API key:
    echo   1. Go to https://www.nuget.org
    echo   2. Sign in or create an account
    echo   3. Go to Account Settings -^> API Keys
    echo   4. Create a new API key with "Push" scope
    echo.
    pause
    exit /b 1
)

set API_KEY=%~1

REM Find the latest package
for /f "delims=" %%i in ('dir /b /od Mikeys.Playwright.Mcp\nupkg\Mikeys.Playwright.Mcp.*.nupkg 2^>nul') do set PACKAGE=%%i

if "%PACKAGE%"=="" (
    echo No package found! Run pack-tool.bat first.
    pause
    exit /b 1
)

echo Found package: %PACKAGE%
echo.

echo Publishing to NuGet.org...
dotnet nuget push "Mikeys.Playwright.Mcp\nupkg\%PACKAGE%" --api-key %API_KEY% --source https://api.nuget.org/v3/index.json

if %ERRORLEVEL% == 0 (
    echo.
    echo ========================================
    echo Package published successfully!
    echo ========================================
    echo.
    echo Users can now install with:
    echo   dotnet tool install -g Mikeys.Playwright.Mcp
    echo.
) else (
    echo.
    echo ========================================
    echo Publishing failed!
    echo ========================================
    echo Please check your API key and network connection.
    echo.
)

pause