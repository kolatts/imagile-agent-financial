using System.Text.Json;
using Microsoft.Playwright;

namespace FinancialAgent.Tools;

public class BrowserTools : IAsyncDisposable
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IPage? _page;
    private readonly ILogger<BrowserTools> _logger;

    public BrowserTools(ILogger<BrowserTools> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    private async Task EnsureBrowserInitializedAsync()
    {
        if (_browser != null) return;

        _logger.LogInformation("Initializing Playwright browser (headed mode)");

        _playwright = await Playwright.CreateAsync();

        // Launch in HEADED mode (visible browser window)
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false, // IMPORTANT: Visible browser for MFA
            Args = new[] { "--start-maximized" }
        });

        _page = await _browser.NewPageAsync();
        await _page.SetViewportSizeAsync(1920, 1080);

        _logger.LogInformation("Browser initialized successfully");
    }

    public async Task<string> NavigateToUrlAsync(object input, CancellationToken cancellationToken)
    {
        await EnsureBrowserInitializedAsync();

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<NavigateInput>(json)
            ?? throw new ArgumentException("Invalid input for navigate_to_url");

        _logger.LogInformation("Navigating to: {Url}", data.Url);

        await _page!.GotoAsync(data.Url, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.NetworkIdle,
            Timeout = 60000
        });

        var title = await _page.TitleAsync();
        return $"Successfully navigated to: {data.Url}. Page title: {title}";
    }

    public async Task<string> ClickElementAsync(object input, CancellationToken cancellationToken)
    {
        if (_page == null)
            throw new InvalidOperationException("Browser not initialized. Navigate to a page first.");

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<ClickInput>(json)
            ?? throw new ArgumentException("Invalid input for click_element");

        _logger.LogInformation("Clicking element: {Selector}", data.Selector);

        await _page.ClickAsync(data.Selector, new PageClickOptions { Timeout = 10000 });

        return $"Successfully clicked element: {data.Selector}";
    }

    public async Task<string> TypeTextAsync(object input, CancellationToken cancellationToken)
    {
        if (_page == null)
            throw new InvalidOperationException("Browser not initialized. Navigate to a page first.");

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<TypeTextInput>(json)
            ?? throw new ArgumentException("Invalid input for type_text");

        _logger.LogInformation("Typing text into: {Selector}", data.Selector);

        await _page.FillAsync(data.Selector, data.Text);

        if (data.PressEnter == true)
        {
            await _page.PressAsync(data.Selector, "Enter");
        }

        return $"Successfully typed text into: {data.Selector}";
    }

    public async Task<string> GetPageContentAsync(object input, CancellationToken cancellationToken)
    {
        if (_page == null)
            throw new InvalidOperationException("Browser not initialized. Navigate to a page first.");

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<GetContentInput>(json);

        string content;
        if (!string.IsNullOrEmpty(data?.Selector))
        {
            _logger.LogInformation("Getting content from element: {Selector}", data.Selector);
            var element = await _page.QuerySelectorAsync(data.Selector);
            content = element != null ? await element.TextContentAsync() ?? "" : "";
        }
        else
        {
            _logger.LogInformation("Getting full page content");
            content = await _page.TextContentAsync("body") ?? "";
        }

        // Truncate if too long (Claude has token limits)
        if (content.Length > 50000)
        {
            content = content.Substring(0, 50000) + "\n\n[Content truncated...]";
        }

        return content;
    }

    public async Task<string> TakeScreenshotAsync(object input, CancellationToken cancellationToken)
    {
        if (_page == null)
            throw new InvalidOperationException("Browser not initialized. Navigate to a page first.");

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<ScreenshotInput>(json);

        _logger.LogInformation("Taking screenshot");

        var screenshotPath = Path.Combine(Path.GetTempPath(), $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");

        await _page.ScreenshotAsync(new PageScreenshotOptions
        {
            Path = screenshotPath,
            FullPage = data?.FullPage ?? false
        });

        return $"Screenshot saved to: {screenshotPath}";
    }

    public async Task<string> WaitForUserInputAsync(object input, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<WaitForUserInput>(json)
            ?? throw new ArgumentException("Invalid input for wait_for_user_input");

        var timeout = data.TimeoutSeconds ?? 120;

        _logger.LogWarning("WAITING FOR USER INPUT: {Message}", data.Message);
        Console.WriteLine();
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine($"║  MFA REQUIRED - Please complete the following:              ║");
        Console.WriteLine($"║  {data.Message,-58} ║");
        Console.WriteLine($"║  Press ENTER in this console when done (timeout: {timeout}s)     ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        // Wait for user to press Enter or timeout
        var readTask = Task.Run(() => Console.ReadLine(), cancellationToken);
        var timeoutTask = Task.Delay(TimeSpan.FromSeconds(timeout), cancellationToken);

        var completedTask = await Task.WhenAny(readTask, timeoutTask);

        if (completedTask == timeoutTask)
        {
            return $"TIMEOUT: User did not respond within {timeout} seconds";
        }

        return "User confirmed completion of interactive step";
    }

    public async ValueTask DisposeAsync()
    {
        if (_page != null)
        {
            await _page.CloseAsync();
            _page = null;
        }

        if (_browser != null)
        {
            await _browser.CloseAsync();
            await _browser.DisposeAsync();
            _browser = null;
        }

        _playwright?.Dispose();
        _playwright = null;

        GC.SuppressFinalize(this);
    }

    // Input DTOs
    private class NavigateInput { public string Url { get; set; } = string.Empty; }
    private class ClickInput { public string Selector { get; set; } = string.Empty; }
    private class TypeTextInput
    {
        public string Selector { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public bool? PressEnter { get; set; }
    }
    private class GetContentInput { public string? Selector { get; set; }  }
    private class ScreenshotInput { public bool? FullPage { get; set; } }
    private class WaitForUserInput
    {
        public string Message { get; set; } = string.Empty;
        public int? TimeoutSeconds { get; set; }
    }
}
