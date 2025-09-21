#!/bin/bash

echo "========================================"
echo "Building and Packing Mikeys.Playwright.Mcp"
echo "========================================"

cd Mikeys.Playwright.Mcp

echo "Cleaning previous builds..."
dotnet clean -c Release

echo "Building in Release mode..."
dotnet build -c Release

echo "Creating NuGet package..."
dotnet pack -c Release

echo ""
echo "========================================"
echo "Package created successfully!"
echo "========================================"
echo ""
echo "Package location: Mikeys.Playwright.Mcp/nupkg/"
echo ""
echo "To test locally:"
echo "  dotnet tool uninstall -g Mikeys.Playwright.Mcp"
echo "  dotnet tool install -g --add-source ./Mikeys.Playwright.Mcp/nupkg Mikeys.Playwright.Mcp"
echo ""