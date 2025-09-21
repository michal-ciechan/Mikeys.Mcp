#!/bin/bash

echo "========================================"
echo "Publishing Mikeys.Playwright.Mcp to NuGet"
echo "========================================"
echo ""

# Check if API key is provided as argument
if [ -z "$1" ]; then
    echo "Please provide your NuGet API key"
    echo "Usage: ./publish-nuget.sh YOUR_API_KEY"
    echo ""
    echo "To get an API key:"
    echo "  1. Go to https://www.nuget.org"
    echo "  2. Sign in or create an account"
    echo "  3. Go to Account Settings -> API Keys"
    echo "  4. Create a new API key with 'Push' scope"
    echo ""
    exit 1
fi

API_KEY=$1

# Find the latest package
PACKAGE=$(ls -t Mikeys.Playwright.Mcp/nupkg/Mikeys.Playwright.Mcp.*.nupkg 2>/dev/null | head -1)

if [ -z "$PACKAGE" ]; then
    echo "No package found! Run ./pack-tool.sh first."
    exit 1
fi

echo "Found package: $PACKAGE"
echo ""

echo "Publishing to NuGet.org..."
dotnet nuget push "$PACKAGE" --api-key $API_KEY --source https://api.nuget.org/v3/index.json

if [ $? -eq 0 ]; then
    echo ""
    echo "========================================"
    echo "Package published successfully!"
    echo "========================================"
    echo ""
    echo "Users can now install with:"
    echo "  dotnet tool install -g Mikeys.Playwright.Mcp"
    echo ""
else
    echo ""
    echo "========================================"
    echo "Publishing failed!"
    echo "========================================"
    echo "Please check your API key and network connection."
    echo ""
fi