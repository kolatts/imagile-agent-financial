using FinancialAgent.Services;
using FinancialAgent.Tools;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);

// Register our services
builder.Services.AddSingleton(sp =>
{
    var apiKey = builder.Configuration["ANTHROPIC_API_KEY"]
        ?? throw new InvalidOperationException("ANTHROPIC_API_KEY not configured");
    var logger = sp.GetRequiredService<ILogger<ClaudeApiClient>>();
    return new ClaudeApiClient(apiKey, logger);
});

builder.Services.AddSingleton<BrowserTools>();
builder.Services.AddSingleton<ExcelTools>();
builder.Services.AddSingleton<AzureTools>();
builder.Services.AddSingleton<ToolExecutor>();
builder.Services.AddTransient<AgentOrchestrator>();

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

// Install Playwright browsers on startup (only needed first time)
try
{
    Console.WriteLine("Checking Playwright installation...");
    Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
    Console.WriteLine("Playwright browsers installed successfully");
}
catch (Exception ex)
{
    Console.WriteLine($"Warning: Could not install Playwright browsers: {ex.Message}");
    Console.WriteLine("You may need to run: pwsh bin/Debug/net8.0/playwright.ps1 install chromium");
}

Console.WriteLine("Financial Agent API starting...");
Console.WriteLine($"Environment: {app.Environment.EnvironmentName}");
Console.WriteLine($"Accounting Path: {builder.Configuration["ACCOUNTING_PATH"]}");
Console.WriteLine($"Excel File: {builder.Configuration["EXCEL_FILE"]}");

app.Run();
