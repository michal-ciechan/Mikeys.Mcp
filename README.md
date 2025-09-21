# Mikey's Playwright MCP Server

A .NET-based MCP (Model Context Protocol) server that provides Playwright browser automation capabilities through stdio communication.

## Features

This MCP server exposes the following Playwright browser tools:

- **Navigate** - Navigate to a URL
- **Click** - Click an element on the page
- **Type** - Type text into an element
- **Screenshot** - Take a screenshot of the page
- **GetText** - Get text from an element
- **GetHtml** - Download HTML content of the page
- **WaitForSelector** - Wait for a selector to appear
- **Evaluate** - Evaluate JavaScript in the page
- **GoBack/GoForward** - Navigate browser history
- **Reload** - Reload the current page
- **GetUrl** - Get current page URL
- **Fill** - Fill form fields
- **SelectOption** - Select dropdown options
- **SetCheckbox** - Check/uncheck checkboxes
- **CloseBrowser** - Close the browser

## Prerequisites

- .NET 9.0 SDK or later
- Windows, macOS, or Linux
- Playwright browsers (installed during setup)

## Installation

### Quick Setup

1. Clone this repository:
   ```bash
   git clone <repository-url>
   cd playwright-mcp-wrapper
   ```

2. Build the project:
   ```bash
   cd Mikeys.Playwright.Mcp
   dotnet build
   ```

3. Install Playwright browsers:
   ```bash
   # Windows
   powershell -File bin/Debug/net9.0/playwright.ps1 install

   # Or use the provided batch file from the root directory
   install-browsers.bat
   ```

## Adding to Claude Desktop

To use this MCP server with Claude Desktop, add it to your Claude configuration:

### Using Claude MCP Add Command

Add the server by pointing to the full path of the .csproj file. Note that all arguments after the command name must be wrapped in quotes, with inner quotes escaped:

```bash
claude mcp add mikeys-playwright-mcp "dotnet run --project \"C:\path\to\Mikeys.Playwright.Mcp\Mikeys.Playwright.Mcp\Mikeys.Playwright.Mcp.csproj\""
```

For example, on Windows:
```bash
claude mcp add mikeys-playwright-mcp dotnet "run --project \"C:\src\Mikeys.Playwright.Mcp\Mikeys.Playwright.Mcp\Mikeys.Playwright.Mcp.csproj\""
```

On macOS/Linux:
```bash
claude mcp add mikeys-playwright-mcp "dotnet run --project \"/path/to/Mikeys.Playwright.Mcp/Mikeys.Playwright.Mcp/Mikeys.Playwright.Mcp.csproj\""
```

This approach ensures the server runs from the correct location regardless of your current directory.

### Manual Configuration

Alternatively, you can manually edit your Claude Desktop configuration file:

**Windows:** `%APPDATA%\Claude\claude_desktop_config.json`
**macOS:** `~/Library/Application Support/Claude/claude_desktop_config.json`

Add the following to the `mcpServers` section:

```json
{
  "mcpServers": {
    "mikeys-playwright-mcp": {
      "type": "stdio",
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "C:\\src\\Mikeys.Playwright.Mcp\\Mikeys.Playwright.Mcp\\Mikeys.Playwright.Mcp.csproj"
      ],
      "env": {}
    }
  }
}
```

Or using the `cwd` approach:

```json
{
  "mcpServers": {
    "mikeys-playwright-mcp": {
      "command": "dotnet",
      "args": ["run"],
      "cwd": "C:\\Users\\lndco\\OneDrive\\Parents\\ApartamentyStrona\\playwright-mcp-wrapper\\Mikeys.Playwright.Mcp"
    }
  }
}
```

Make sure to:
- Replace the `cwd` path with your actual PlaywrightMcpServer directory path
- Use double backslashes (`\\`) for Windows paths in JSON
- Restart Claude Desktop after making configuration changes

## Usage in Claude

Once configured, you can use browser automation commands in Claude. For example:

- "Navigate to https://example.com"
- "Click the submit button"
- "Take a screenshot of the page"
- "Get the text from the main heading"
- "Fill in the email field with test@example.com"
- "Evaluate document.title in the browser"

## Running Standalone

To run the server standalone for testing:

```bash
cd Mikeys.Playwright.Mcp
dotnet run
```

Or use the provided batch file:
```bash
run-server.bat
```

The server will start and listen for MCP commands via stdio.

## Configuration

The server can be configured through the `appsettings.json` file:

```json
{
  "Playwright": {
    "Headless": true,
    "BrowserType": "Chromium",
    "Timeout": 30000
  }
}
```

## Example Tool Usage

### Navigate to a URL
```json
{
  "tool": "playwright_navigate",
  "arguments": {
    "url": "https://example.com"
  }
}
```

### Click an Element
```json
{
  "tool": "playwright_click",
  "arguments": {
    "selector": "button#submit"
  }
}
```

### Take a Screenshot
```json
{
  "tool": "playwright_screenshot",
  "arguments": {
    "path": "screenshot.png",
    "fullPage": true
  }
}
```

### Get HTML Content
```json
{
  "tool": "playwright_get_html",
  "arguments": {
    "filename": "page-content.html"
  }
}
```
Note: If filename is omitted and content is less than 20K chars, HTML is returned directly. For larger content, it's automatically saved to a temp file.

## Project Structure

```
playwright-mcp-wrapper/
├── Mikeys.Playwright.Mcp/        # Main .NET project
│   ├── Program.cs                # MCP server implementation
│   ├── Mikeys.Playwright.Mcp.csproj # Project file with tool configuration
│   ├── appsettings.json          # Configuration file
│   └── nupkg/                    # Generated NuGet packages (after packing)
├── README.md                     # This documentation
├── NuGet.Config                  # NuGet sources configuration
├── .gitignore                    # Git ignore rules
│
├── install-browsers.bat          # Install Playwright browsers
├── run-server.bat                # Run the server locally
├── pack-tool.bat                 # Build and pack as .NET tool
├── test-tool-local.bat           # Test tool installation locally
├── publish-nuget.bat             # Publish to NuGet.org
│
└── *.sh                          # Linux/macOS equivalent scripts

## Scripts Reference

### install-browsers.bat
Installs Playwright browser binaries (Chromium, Firefox, WebKit). Run this after first clone or when updating Playwright version.

### run-server.bat
Runs the MCP server directly from source for development/testing without installing as a global tool.

### pack-tool.bat
- Cleans previous builds
- Builds the project in Release mode
- Creates a NuGet package in `Mikeys.Playwright.Mcp/nupkg/`
- Shows instructions for local testing

### test-tool-local.bat
- Uninstalls any existing global installation
- Installs the tool from the local package
- Confirms successful installation
- Provides command to add to Claude Desktop

### publish-nuget.bat
- Requires NuGet API key as argument
- Finds the latest package in nupkg directory
- Publishes to NuGet.org
- Provides installation instructions for end users

Usage: `publish-nuget.bat YOUR_API_KEY`

## Development

This server is built using:
- ModelContextProtocol 0.3.0-preview.4
- Microsoft.Playwright 1.55.0
- Microsoft.Extensions.Hosting 9.0.9
- .NET 9.0

## Publishing as a .NET Tool

### Quick Start for Publishing

To package this MCP server as a .NET global tool that can be installed via NuGet:

```bash
# 1. Pack the tool
pack-tool.bat

# 2. Test locally
test-tool-local.bat

# 3. Get NuGet API key from https://www.nuget.org
# 4. Publish to NuGet
publish-nuget.bat YOUR_API_KEY
```

### Step 1: Configure as .NET Tool

The project is already configured as a .NET tool in `Mikeys.Playwright.Mcp/Mikeys.Playwright.Mcp.csproj` with:
- `PackAsTool`: true
- `ToolCommandName`: mikeys.playwright.mcp
- Package metadata (ID, version, description, etc.)

### Step 2: Pack the Tool

Use the provided script to create a NuGet package:

```bash
# Windows
pack-tool.bat

# Linux/macOS
./pack-tool.sh

# Or manually
cd Mikeys.Playwright.Mcp
dotnet pack -c Release
```

This creates a `.nupkg` file in `Mikeys.Playwright.Mcp/nupkg/` directory (approximately 200MB including all Playwright dependencies).

### Step 3: Test Locally

Use the provided test script to install and test the tool locally:

```bash
# Windows
test-tool-local.bat

# Or manually:
# 1. Uninstall if previously installed
dotnet tool uninstall -g Mikeys.Playwright.Mcp

# 2. Install from local package (first time)
dotnet tool install -g --add-source ./Mikeys.Playwright.Mcp/nupkg Mikeys.Playwright.Mcp

# 3. To upgrade/update an existing installation
dotnet tool update -g --add-source ./Mikeys.Playwright.Mcp/nupkg Mikeys.Playwright.Mcp
```

After installation, test the tool:
```bash
# Run the MCP server
mikeys.playwright.mcp

# The server will start and wait for stdio input
# Press Ctrl+C to exit
```

Once verified, add it to Claude Desktop:
```bash
claude mcp add mikeys-playwright-mcp mikeys.playwright.mcp
```

### Step 4: Publish to NuGet

#### Prerequisites
- Create a NuGet.org account at https://www.nuget.org
- Generate an API key: Account Settings → API Keys → Create

#### Publishing

Use the provided script:

```bash
# Windows (you'll be prompted for API key)
publish-nuget.bat

# Or manually
dotnet nuget push Mikeys.Playwright.Mcp/bin/Release/Mikeys.Playwright.Mcp.*.nupkg --api-key YOUR_API_KEY --source https://api.nuget.org/v3/index.json
```

### Installation from NuGet

Once published, users can install the tool globally:

```bash
dotnet tool install -g Mikeys.Playwright.Mcp
```

And then add it to Claude Desktop:

```bash
claude mcp add mikeys-playwright-mcp mikeys.playwright.mcp
```

### Version Management

Update the version in the `.csproj` file before each release:

```xml
<PackageVersion>1.0.1</PackageVersion>
```

Follow semantic versioning:
- MAJOR.MINOR.PATCH (e.g., 1.0.0)
- Increment MAJOR for breaking changes
- Increment MINOR for new features
- Increment PATCH for bug fixes

## License

MIT