using System;
using System.Text.Json.Serialization;

namespace Mikeys.Playwright.Mcp;

/// <summary>
/// Represents detailed error information following RFC 7807 Problem Details standard
/// </summary>
public class ProblemDetails
{
    /// <summary>
    /// A short, human-readable summary of the problem type
    /// </summary>
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// The HTTP status code or error code
    /// </summary>
    [JsonPropertyName("status")]
    public int Status { get; set; } = 500;

    /// <summary>
    /// A human-readable explanation specific to this occurrence of the problem
    /// </summary>
    [JsonPropertyName("detail")]
    public string Detail { get; set; } = string.Empty;

    /// <summary>
    /// A URI reference that identifies the specific occurrence of the problem
    /// </summary>
    [JsonPropertyName("instance")]
    public string? Instance { get; set; }

    /// <summary>
    /// A URI reference that identifies the problem type
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "about:blank";

    /// <summary>
    /// The selector that was being operated on when the error occurred
    /// </summary>
    [JsonPropertyName("selector")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Selector { get; set; }

    /// <summary>
    /// The URL that was being accessed when the error occurred
    /// </summary>
    [JsonPropertyName("url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Url { get; set; }

    /// <summary>
    /// The JavaScript expression that caused the error
    /// </summary>
    [JsonPropertyName("expression")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Expression { get; set; }

    /// <summary>
    /// The timeout value in milliseconds if the error was timeout-related
    /// </summary>
    [JsonPropertyName("timeout")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Timeout { get; set; }

    /// <summary>
    /// The inner exception message if there was a nested exception
    /// </summary>
    [JsonPropertyName("innerException")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InnerException { get; set; }

    /// <summary>
    /// Stack trace for debugging purposes
    /// </summary>
    [JsonPropertyName("stackTrace")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? StackTrace { get; set; }

    /// <summary>
    /// Timestamp when the error occurred
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Additional context-specific error information
    /// </summary>
    [JsonPropertyName("extensions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, object>? Extensions { get; set; }

    /// <summary>
    /// Creates a ProblemDetails object from an exception
    /// </summary>
    public static ProblemDetails FromException(Exception ex, string? selector = null, string? url = null, string? expression = null, int? timeout = null)
    {
        var problemDetails = new ProblemDetails
        {
            Title = DetermineTitle(ex),
            Status = DetermineStatusCode(ex),
            Detail = ex.Message,
            Type = DetermineType(ex),
            Selector = selector,
            Url = url,
            Expression = expression,
            Timeout = timeout,
            StackTrace = ex.StackTrace,
            Timestamp = DateTime.UtcNow
        };

        if (ex.InnerException != null)
        {
            problemDetails.InnerException = ex.InnerException.Message;
            if (string.IsNullOrEmpty(problemDetails.StackTrace))
            {
                problemDetails.StackTrace = ex.InnerException.StackTrace;
            }
        }

        // Add Playwright-specific error details
        if (ex.GetType().FullName?.Contains("Playwright") == true)
        {
            problemDetails.Extensions = new Dictionary<string, object>();

            // Extract additional information from Playwright exceptions
            if (ex.Data.Count > 0)
            {
                foreach (var key in ex.Data.Keys)
                {
                    if (key != null)
                    {
                        problemDetails.Extensions[key.ToString()!] = ex.Data[key] ?? "null";
                    }
                }
            }

            // Try to extract browser console errors if available
            if (ex.Message.Contains("Console error"))
            {
                problemDetails.Extensions["browserConsoleError"] = true;
            }

            // Check for network errors
            if (ex.Message.Contains("net::") || ex.Message.Contains("Network"))
            {
                problemDetails.Extensions["networkError"] = true;
            }
        }

        return problemDetails;
    }

    private static string DetermineTitle(Exception ex)
    {
        return ex switch
        {
            TimeoutException => "Operation Timeout",
            InvalidOperationException => "Invalid Operation",
            ArgumentException => "Invalid Argument",
            NotSupportedException => "Not Supported",
            _ when ex.GetType().Name.Contains("Playwright") => "Playwright Error",
            _ when ex.Message.Contains("selector") => "Selector Error",
            _ when ex.Message.Contains("navigation") => "Navigation Error",
            _ when ex.Message.Contains("timeout") => "Timeout Error",
            _ => "Unexpected Error"
        };
    }

    private static int DetermineStatusCode(Exception ex)
    {
        return ex switch
        {
            TimeoutException => 408, // Request Timeout
            ArgumentNullException => 400, // Bad Request (more specific, must come before ArgumentException)
            ArgumentException => 400, // Bad Request
            InvalidOperationException => 409, // Conflict
            NotSupportedException => 501, // Not Implemented
            UnauthorizedAccessException => 403, // Forbidden
            _ when ex.Message.Contains("not found") => 404, // Not Found
            _ when ex.Message.Contains("timeout") => 408, // Request Timeout
            _ => 500 // Internal Server Error
        };
    }

    private static string DetermineType(Exception ex)
    {
        var baseUrl = "https://playwright.dev/dotnet/docs/api/";

        return ex switch
        {
            TimeoutException => baseUrl + "class-timeouterror",
            _ when ex.GetType().Name == "PlaywrightException" => baseUrl + "class-playwrighterror",
            _ when ex.Message.Contains("selector") => baseUrl + "selectors",
            _ when ex.Message.Contains("navigation") => baseUrl + "navigations",
            _ => "about:blank"
        };
    }
}

/// <summary>
/// Result wrapper for MCP tool responses
/// </summary>
public class McpToolResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Data { get; set; }

    [JsonPropertyName("error")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProblemDetails? Error { get; set; }

    public static McpToolResult Ok(object? data = null)
    {
        return new McpToolResult
        {
            Success = true,
            Data = data
        };
    }

    public static McpToolResult Fail(ProblemDetails error)
    {
        return new McpToolResult
        {
            Success = false,
            Error = error
        };
    }

    public static McpToolResult Fail(Exception ex, string? selector = null, string? url = null, string? expression = null, int? timeout = null)
    {
        return new McpToolResult
        {
            Success = false,
            Error = ProblemDetails.FromException(ex, selector, url, expression, timeout)
        };
    }
}