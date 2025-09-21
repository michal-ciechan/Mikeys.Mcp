@echo off
echo ========================================
echo Testing Mikeys.Playwright.Mcp Tool Locally
echo ========================================
echo.

echo Uninstalling previous version (if any)...
dotnet tool uninstall -g Mikeys.Playwright.Mcp 2>nul

echo.
echo Installing from local package...
dotnet tool install -g --add-source ./Mikeys.Playwright.Mcp/nupkg Mikeys.Playwright.Mcp

if %ERRORLEVEL% == 0 (
    echo.
    echo ========================================
    echo Installation successful!
    echo ========================================
    echo.
    echo You can now run: mikeys.playwright.mcp
    echo.
    echo To add to Claude Code for current project:
    echo   claude mcp add mikeys-playwright-mcp mikeys.playwright.mcp
    echo To add to Claude Code for all projects (user scope):
    echo   claude mcp add --scope user mikeys-playwright-mcp mikeys.playwright.mcp
    echo.
) else (
    echo.
    echo ========================================
    echo Installation failed!
    echo ========================================
    echo Make sure you ran pack-tool.bat first.
    echo.
)

pause