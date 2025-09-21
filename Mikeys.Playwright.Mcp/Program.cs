using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using Microsoft.Playwright;
using System.ComponentModel;
using System.Text.Json;
using ZLogger;
using ZLogger.Providers;
using Mikeys.Playwright.Mcp;

var builder = Host.CreateApplicationBuilder(args);

// Configure ZLogger for both console (stderr) and file logging
var logFile = Path.Combine(Path.GetTempPath(), $"mikeys-playwright-mcp-{DateTime.Now:yyyyMMdd-HHmmss}.log");

builder.Logging.ClearProviders();
builder.Logging.AddZLoggerConsole(options =>
{
    options.UseJsonFormatter();
});
builder.Logging.AddZLoggerFile(logFile, options =>
{
    options.UseJsonFormatter();
});
builder.Logging.AddZLoggerRollingFile(
    options =>
    {
        options.UseJsonFormatter();
        options.RollingInterval = RollingInterval.Day;
        options.RollingSizeKB = 10240; // Roll after 10MB
        options.FilePathSelector = (timestamp, sequenceNumber) =>
            Path.Combine(Path.GetTempPath(), "mikeys-playwright-mcp", $"mikeys-playwright-mcp-{timestamp:yyyyMMdd}-{sequenceNumber:000}.log");
    });

// Register services
builder.Services.AddSingleton<BrowserService>();

// Configure MCP server
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();

// Browser service to manage Playwright browser instance
public class BrowserService
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;
    private IPage? _page;
    private readonly ILogger<BrowserService> _logger;
    private bool _isConnectedBrowser = false;
    private static readonly string CDP_ENDPOINT_FILE = Path.Combine(Path.GetTempPath(), "mikeys-playwright-mcp_cdp_endpoint.txt");

    public BrowserService(ILogger<BrowserService> logger)
    {
        _logger = logger;
    }

    private async Task InitializePlaywrightAsync()
    {
        if (_playwright == null)
        {
            _playwright = await Playwright.CreateAsync();
            _logger.LogInformation("Playwright initialized");
        }
    }

    private async Task<bool> TryConnectToExistingBrowserAsync()
    {
        try
        {
            if (!File.Exists(CDP_ENDPOINT_FILE))
            {
                _logger.LogInformation("No CDP endpoint file found");
                return false;
            }

            var cdpEndpoint = File.ReadAllText(CDP_ENDPOINT_FILE).Trim();
            if (string.IsNullOrEmpty(cdpEndpoint))
            {
                _logger.LogInformation("CDP endpoint file is empty");
                return false;
            }

            _logger.LogInformation($"Attempting to connect to existing browser at: {cdpEndpoint}");

            _browser = await _playwright!.Chromium.ConnectOverCDPAsync(cdpEndpoint);
            _isConnectedBrowser = true;
            _logger.LogInformation("Successfully connected to existing browser");

            var contexts = _browser.Contexts;
            if (contexts.Count > 0)
            {
                _context = contexts[0];
                _logger.LogInformation("Using existing browser context");

                var pages = _context.Pages;
                if (pages.Count > 0)
                {
                    _page = pages[0];
                    _logger.LogInformation("Using existing page");
                }
                else
                {
                    _page = await _context.NewPageAsync();
                    _logger.LogInformation("Created new page in existing context");
                }
            }
            else
            {
                _context = await _browser.NewContextAsync(new BrowserNewContextOptions
                {
                    UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
                    ViewportSize = new ViewportSize { Width = 1920, Height = 1080 }
                });
                _page = await _context.NewPageAsync();
                _logger.LogInformation("Created new context and page in connected browser");
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to connect to existing browser: {ex.Message}");
            if (File.Exists(CDP_ENDPOINT_FILE))
            {
                try
                {
                    File.Delete(CDP_ENDPOINT_FILE);
                }
                catch (Exception e)
                {
                    _logger.LogWarning($"Failed to delete invalid CDP endpoint file, will try to rename it: {e.Message}");

                    // If deletion fails, try renaming the file to avoid repeated failures
                    // Use a timestamp to ensure unique filename
                    var backupFile = $"{CDP_ENDPOINT_FILE}.{DateTime.Now:yyyyMMdd-HHmmss}.bak";
                    File.Move(CDP_ENDPOINT_FILE, backupFile);
                    _logger.LogInformation($"Renamed invalid CDP endpoint file to: {backupFile}");
                }
            }
            return false;
        }
    }

    public async Task<IPage> GetPageAsync()
    {
        await InitializePlaywrightAsync();

        if (_page == null && _playwright != null)
        {
            // First try to connect to an existing browser
            if (!await TryConnectToExistingBrowserAsync())
            {
                // Launch a new browser with CDP enabled
                var launchOptions = new BrowserTypeLaunchOptions
                {
                    Headless = false,
                    Args = new[]
                    {
                        "--disable-blink-features=AutomationControlled",
                        "--remote-debugging-port=9222",
                        "--remote-debugging-address=127.0.0.1"
                    }
                };

                _browser = await _playwright.Chromium.LaunchAsync(launchOptions);
                _isConnectedBrowser = false;
                _logger.LogInformation("Browser launched in visible mode with CDP enabled");

                // Save CDP endpoint for future connections
                try
                {
                    var cdpEndpoint = $"http://127.0.0.1:9222";
                    File.WriteAllText(CDP_ENDPOINT_FILE, cdpEndpoint);
                    _logger.LogInformation($"Saved CDP endpoint to {CDP_ENDPOINT_FILE}");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to save CDP endpoint: {ex.Message}");
                }

                _context = await _browser.NewContextAsync(new BrowserNewContextOptions
                {
                    UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36",
                    ViewportSize = new ViewportSize { Width = 1920, Height = 1080 }
                });
                _logger.LogInformation("Browser context created");

                _page = await _context.NewPageAsync();
                _page.SetDefaultTimeout(5000); // Set default timeout to 5 seconds
                _logger.LogInformation("New page created");
            }
        }

        return _page!;
    }

    public async Task CloseAsync()
    {
        // Only close the browser if we launched it ourselves (not connected)
        if (_browser != null && !_isConnectedBrowser)
        {
            await _browser.CloseAsync();
            _logger.LogInformation("Browser closed");

            // Clean up CDP endpoint file since browser is closed
            if (File.Exists(CDP_ENDPOINT_FILE))
            {
                File.Delete(CDP_ENDPOINT_FILE);
            }
        }
        else if (_isConnectedBrowser)
        {
            _logger.LogInformation("Keeping connected browser open");
        }

        _browser = null;
        _context = null;
        _page = null;
        _playwright?.Dispose();
        _playwright = null;
    }
}

[McpServerToolType]
public class PlaywrightTools
{
    private readonly BrowserService _browserService;
    private readonly ILogger<PlaywrightTools> _logger;

    public PlaywrightTools(BrowserService browserService, ILogger<PlaywrightTools> logger)
    {
        _browserService = browserService;
        _logger = logger;
    }

    [McpServerTool]
    [Description("Navigate to a URL in the browser")]
    public async Task<object> Navigate(string url)
    {
        try
        {
            _logger.LogInformation($"Navigating to {url}");
            var page = await _browserService.GetPageAsync();
            var response = await page.GotoAsync(url);

            // Check if navigation was successful
            if (response != null && !response.Ok)
            {
                _logger.LogWarning($"Navigation to {url} returned status {response.Status}");
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Navigation Failed",
                    Status = response.Status,
                    Detail = $"Navigation to {url} returned HTTP status {response.Status}",
                    Url = url,
                    Type = "https://playwright.dev/dotnet/docs/api/class-response"
                });
            }

            return McpToolResult.Ok(new { url = page.Url, title = await page.TitleAsync() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error navigating to {url}");
            return McpToolResult.Fail(ex, url: url);
        }
    }

    [McpServerTool]
    [Description("Click an element on the page by CSS selector")]
    public async Task<object> Click(string selector)
    {
        try
        {
            _logger.LogInformation($"Clicking element: {selector}");
            var page = await _browserService.GetPageAsync();

            // Check if element exists before clicking
            var elementCount = await page.Locator(selector).CountAsync();
            if (elementCount == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No element found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            await page.ClickAsync(selector);
            return McpToolResult.Ok(new { selector = selector, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error clicking element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Type text into an element")]
    public async Task<object> Type(string selector, string text)
    {
        try
        {
            _logger.LogInformation($"Typing into element: {selector}");
            var page = await _browserService.GetPageAsync();

            // Check if element exists
            var elementCount = await page.Locator(selector).CountAsync();
            if (elementCount == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No element found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            await page.Locator(selector).PressSequentiallyAsync(text);
            return McpToolResult.Ok(new { selector = selector, text = text, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error typing into element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Take a screenshot of the page")]
    public async Task<object> Screenshot(string? path = null, bool fullPage = false)
    {
        try
        {
            _logger.LogInformation("Taking screenshot");
            var page = await _browserService.GetPageAsync();
            var options = new PageScreenshotOptions { FullPage = fullPage };

            if (!string.IsNullOrEmpty(path))
            {
                options.Path = path;
                await page.ScreenshotAsync(options);
                return McpToolResult.Ok(new { path = path, url = page.Url });
            }
            else
            {
                var bytes = await page.ScreenshotAsync(options);
                return McpToolResult.Ok(new { data = Convert.ToBase64String(bytes), url = page.Url });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error taking screenshot");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Get text content from an element")]
    public async Task<object> GetText(string selector, int depth = 0, int count = 1)
    {
        try
        {
            _logger.LogInformation($"Getting text from element: {selector} with depth: {depth} and count: {count}");
            var page = await _browserService.GetPageAsync();

            // Get matching elements
            var elements = await page.QuerySelectorAllAsync(selector);

            if (elements.Count == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No elements found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            // Limit to requested count
            var elementsToProcess = elements.Take(count).ToList();
            var results = new List<object>();

            foreach (var element in elementsToProcess)
            {
                string text;

                if (depth == 0)
                {
                    // Just get direct text content
                    text = await element.TextContentAsync() ?? "";
                }
                else
                {
                    // Get text from element and its descendants up to specified depth
                    text = await element.EvaluateAsync<string>(@"(element, maxDepth) => {
                        function getTextWithDepth(node, currentDepth, maxDepth) {
                            if (currentDepth > maxDepth) return '';

                            let text = '';

                            for (let child of node.childNodes) {
                                if (child.nodeType === Node.TEXT_NODE) {
                                    text += child.textContent.trim() + ' ';
                                } else if (child.nodeType === Node.ELEMENT_NODE && currentDepth < maxDepth) {
                                    text += getTextWithDepth(child, currentDepth + 1, maxDepth);
                                }
                            }

                            return text;
                        }

                        return getTextWithDepth(element, 0, maxDepth).trim();
                    }", depth);
                }

                results.Add(new { element = selector, text = text.Trim() });
            }

            // Return single result if count is 1, array otherwise
            if (count == 1 && results.Count == 1)
            {
                return McpToolResult.Ok(new { text = ((dynamic)results[0]).text });
            }

            return McpToolResult.Ok(new { results = results, totalFound = elements.Count, returned = results.Count });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting text from element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Get outer HTML content from an element")]
    public async Task<object> GetOuterHtml(string selector, int depth = 0, int count = 1)
    {
        try
        {
            _logger.LogInformation($"Getting outer HTML from element: {selector} with depth: {depth} and count: {count}");
            var page = await _browserService.GetPageAsync();

            // Get matching elements
            var elements = await page.QuerySelectorAllAsync(selector);

            if (elements.Count == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No elements found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            // Limit to requested count
            var elementsToProcess = elements.Take(count).ToList();
            var results = new List<object>();

            foreach (var element in elementsToProcess)
            {
                string html;

                if (depth == 0)
                {
                    // Just get the outer HTML of the element itself
                    html = await element.EvaluateAsync<string>("element => element.outerHTML");
                }
                else
                {
                    // Get HTML with limited depth
                    html = await element.EvaluateAsync<string>(
                        """
                        (element, maxDepth) => {
                            function getHtmlWithDepth(node, currentDepth, maxDepth) {
                                if (currentDepth > maxDepth) {
                                    return '...';
                                }

                                if (node.nodeType === Node.TEXT_NODE) {
                                    return node.textContent;
                                }

                                if (node.nodeType !== Node.ELEMENT_NODE) {
                                    return '';
                                }

                                let html = '<' + node.tagName.toLowerCase();

                                // Add attributes
                                for (let attr of node.attributes) {
                                    html += ' ' + attr.name + '=\"' + attr.value.replace(/\"/g, '&quot;') + '\"';
                                }

                                html += '>';

                                // Add children if within depth limit
                                if (currentDepth < maxDepth) {
                                    for (let child of node.childNodes) {
                                        html += getHtmlWithDepth(child, currentDepth + 1, maxDepth);
                                    }
                                } else if (node.childNodes.length > 0) {
                                    html += '...';
                                }

                                html += '</' + node.tagName.toLowerCase() + '>';
                                return html;
                            }

                            return getHtmlWithDepth(element, 0, maxDepth);
                        }
                        """, depth);
                }

                results.Add(new { element = selector, html = html });
            }

            // Return single result if count is 1, array otherwise
            if (count == 1 && results.Count == 1)
            {
                return McpToolResult.Ok(new { html = ((dynamic)results[0]).html });
            }

            return McpToolResult.Ok(new { results = results, totalFound = elements.Count, returned = results.Count });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting HTML from element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Wait for a selector to appear on the page")]
    public async Task<object> WaitForSelector(string selector, int? timeout = null)
    {
        try
        {
            _logger.LogInformation($"Waiting for selector: {selector}");
            var page = await _browserService.GetPageAsync();
            var options = new PageWaitForSelectorOptions();
            if (timeout.HasValue)
            {
                options.Timeout = timeout.Value;
            }

            var element = await page.WaitForSelectorAsync(selector, options);
            if (element == null)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Wait Failed",
                    Status = 404,
                    Detail = $"Element with selector '{selector}' did not appear within timeout",
                    Selector = selector,
                    Timeout = timeout,
                    Url = page.Url
                });
            }

            return McpToolResult.Ok(new { selector = selector, url = page.Url });
        }
        catch (TimeoutException ex)
        {
            _logger.LogError(ex, $"Timeout waiting for selector: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(new ProblemDetails
            {
                Title = "Wait Timeout",
                Status = 408,
                Detail = $"Timeout waiting for selector '{selector}' after {timeout ?? 30000}ms",
                Selector = selector,
                Timeout = timeout ?? 30000,
                Url = page.Url,
                StackTrace = ex.StackTrace
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error waiting for selector: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url, timeout: timeout);
        }
    }

    [McpServerTool]
    [Description("Evaluate JavaScript expression in the page context")]
    public async Task<object> Evaluate(string expression)
    {
        try
        {
            _logger.LogInformation("Evaluating JavaScript expression");
            var page = await _browserService.GetPageAsync();
            var result = await page.EvaluateAsync<JsonElement>(expression);

            // log expression and result
            _logger.ZLogInformation($"Evaluated expression: {expression}, Result: {result.ToString()}");

            return McpToolResult.Ok(new { result = result, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error evaluating expression: {expression}");
            var page = await _browserService.GetPageAsync();

            // Check for specific JavaScript errors
            if (ex.Message.Contains("SyntaxError"))
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "JavaScript Syntax Error",
                    Status = 400,
                    Detail = $"Syntax error in JavaScript expression: {ex.Message}",
                    Expression = expression,
                    Url = page.Url,
                    Type = "https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Errors/Syntax_error"
                });
            }

            return McpToolResult.Fail(ex, expression: expression, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Navigate back in browser history")]
    public async Task<object> GoBack()
    {
        try
        {
            _logger.LogInformation("Going back in history");
            var page = await _browserService.GetPageAsync();
            var response = await page.GoBackAsync();

            return McpToolResult.Ok(new { url = page.Url, navigatedBack = response != null });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating back");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Navigate forward in browser history")]
    public async Task<object> GoForward()
    {
        try
        {
            _logger.LogInformation("Going forward in history");
            var page = await _browserService.GetPageAsync();
            var response = await page.GoForwardAsync();

            return McpToolResult.Ok(new { url = page.Url, navigatedForward = response != null });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error navigating forward");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Reload the current page")]
    public async Task<object> Reload()
    {
        try
        {
            _logger.LogInformation("Reloading page");
            var page = await _browserService.GetPageAsync();
            var response = await page.ReloadAsync();

            return McpToolResult.Ok(new { url = page.Url, status = response?.Status });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reloading page");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Get the current page URL")]
    public async Task<object> GetUrl()
    {
        try
        {
            _logger.LogInformation("Getting current URL");
            var page = await _browserService.GetPageAsync();
            var title = await page.TitleAsync();

            return McpToolResult.Ok(new { url = page.Url, title = title });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting URL");
            return McpToolResult.Fail(ex);
        }
    }

    [McpServerTool]
    [Description("Fill a form field with text")]
    public async Task<object> Fill(string selector, string value)
    {
        try
        {
            _logger.LogInformation($"Filling element: {selector}");
            var page = await _browserService.GetPageAsync();

            // Check if element exists
            var elementCount = await page.Locator(selector).CountAsync();
            if (elementCount == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No element found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            await page.FillAsync(selector, value);
            return McpToolResult.Ok(new { selector = selector, value = value, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error filling element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Select an option from a dropdown")]
    public async Task<object> SelectOption(string selector, string value)
    {
        try
        {
            _logger.LogInformation($"Selecting option in element: {selector}");
            var page = await _browserService.GetPageAsync();

            // Check if element exists
            var elementCount = await page.Locator(selector).CountAsync();
            if (elementCount == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No element found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            var selectedValues = await page.SelectOptionAsync(selector, value);
            return McpToolResult.Ok(new { selector = selector, value = value, selectedValues = selectedValues, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error selecting option in element: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Check or uncheck a checkbox")]
    public async Task<object> SetCheckbox(string selector, bool isChecked)
    {
        try
        {
            _logger.LogInformation($"Setting checkbox: {selector} to {isChecked}");
            var page = await _browserService.GetPageAsync();

            // Check if element exists
            var elementCount = await page.Locator(selector).CountAsync();
            if (elementCount == 0)
            {
                return McpToolResult.Fail(new ProblemDetails
                {
                    Title = "Element Not Found",
                    Status = 404,
                    Detail = $"No element found matching selector: {selector}",
                    Selector = selector,
                    Url = page.Url
                });
            }

            if (isChecked)
            {
                await page.CheckAsync(selector);
            }
            else
            {
                await page.UncheckAsync(selector);
            }

            // Verify the checkbox state
            var actualState = await page.IsCheckedAsync(selector);
            if (actualState != isChecked)
            {
                _logger.LogWarning($"Checkbox state mismatch. Expected: {isChecked}, Actual: {actualState}");
            }

            return McpToolResult.Ok(new { selector = selector, isChecked = actualState, url = page.Url });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error setting checkbox: {selector}");
            var page = await _browserService.GetPageAsync();
            return McpToolResult.Fail(ex, selector: selector, url: page.Url);
        }
    }

    [McpServerTool]
    [Description("Close the browser")]
    public async Task<object> CloseBrowser()
    {
        try
        {
            _logger.LogInformation("Closing browser");
            await _browserService.CloseAsync();
            return McpToolResult.Ok(new { message = "Browser closed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error closing browser");
            return McpToolResult.Fail(ex);
        }
    }

    [McpServerTool]
    [Description("Get the HTML content of the current page. If filename is provided, saves to that file. If no filename and content > 20K chars, saves to temp file and returns path.")]
    public async Task<object> GetHtml(string? filename = null)
    {
        try
        {
            _logger.LogInformation($"Getting HTML content{(filename != null ? $" and saving to {filename}" : "")}");
            var page = await _browserService.GetPageAsync();

            // Get the full HTML content of the page
            var htmlContent = await page.ContentAsync();

            // Determine what to do with the content
            if (!string.IsNullOrEmpty(filename))
            {
                // User provided a filename, save to it
                try
                {
                    // Ensure directory exists
                    var directory = Path.GetDirectoryName(filename);
                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                        _logger.LogInformation($"Created directory: {directory}");
                    }

                    // Save the HTML content
                    await File.WriteAllTextAsync(filename, htmlContent);
                    _logger.LogInformation($"HTML content saved to {filename}");

                    return McpToolResult.Ok(new {
                        message = "HTML content saved successfully",
                        path = Path.GetFullPath(filename),
                        size = htmlContent.Length,
                        url = page.Url
                    });
                }
                catch (Exception ioEx)
                {
                    _logger.LogError(ioEx, $"Failed to save HTML to {filename}");
                    return McpToolResult.Fail(new ProblemDetails
                    {
                        Title = "File Save Failed",
                        Status = 500,
                        Detail = $"Failed to save HTML content to {filename}: {ioEx.Message}",
                        Url = page.Url
                    });
                }
            }
            else if (htmlContent.Length > 20000)
            {
                // Content is too large, save to temp file
                try
                {
                    // Create a temp directory for our MCP server
                    var tempDir = Path.Combine(Path.GetTempPath(), "mikeys-playwright-mcp", "html-downloads");
                    if (!Directory.Exists(tempDir))
                    {
                        Directory.CreateDirectory(tempDir);
                        _logger.LogInformation($"Created temp directory: {tempDir}");
                    }

                    // Generate a filename based on the URL and timestamp
                    var uri = new Uri(page.Url);
                    var safeName = uri.Host.Replace(".", "_");
                    var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    var tempFilename = Path.Combine(tempDir, $"{safeName}_{timestamp}.html");

                    // Save the HTML content
                    await File.WriteAllTextAsync(tempFilename, htmlContent);
                    _logger.LogInformation($"Large HTML content saved to temp file: {tempFilename}");

                    return McpToolResult.Ok(new {
                        message = "HTML content saved to temp file (content > 20K)",
                        path = tempFilename,
                        size = htmlContent.Length,
                        url = page.Url
                    });
                }
                catch (Exception ioEx)
                {
                    _logger.LogError(ioEx, "Failed to save HTML to temp file");
                    return McpToolResult.Fail(new ProblemDetails
                    {
                        Title = "Temp File Save Failed",
                        Status = 500,
                        Detail = $"Failed to save large HTML content to temp file: {ioEx.Message}",
                        Url = page.Url
                    });
                }
            }
            else
            {
                // Content is small enough to return directly
                _logger.LogInformation($"Returning HTML content directly ({htmlContent.Length} chars)");
                return McpToolResult.Ok(new {
                    html = htmlContent,
                    size = htmlContent.Length,
                    url = page.Url
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting HTML content");
            try
            {
                var page = await _browserService.GetPageAsync();
                return McpToolResult.Fail(ex, url: page.Url);
            }
            catch
            {
                return McpToolResult.Fail(ex);
            }
        }
    }
}