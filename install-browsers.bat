@echo off
echo Installing Playwright browsers...
cd Mikeys.Playwright.Mcp\bin\Debug\net9.0
pwsh playwright.ps1 install
echo Playwright browsers installed successfully!
pause