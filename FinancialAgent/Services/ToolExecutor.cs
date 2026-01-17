using System.Text.Json;
using FinancialAgent.Tools;

namespace FinancialAgent.Services;

public class ToolExecutor
{
    private readonly BrowserTools _browserTools;
    private readonly ExcelTools _excelTools;
    private readonly AzureTools _azureTools;
    private readonly ILogger<ToolExecutor> _logger;

    public ToolExecutor(
        BrowserTools browserTools,
        ExcelTools excelTools,
        AzureTools azureTools,
        ILogger<ToolExecutor> logger)
    {
        _browserTools = browserTools ?? throw new ArgumentNullException(nameof(browserTools));
        _excelTools = excelTools ?? throw new ArgumentNullException(nameof(excelTools));
        _azureTools = azureTools ?? throw new ArgumentNullException(nameof(azureTools));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> ExecuteToolAsync(string toolName, object input, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Executing tool: {ToolName} with input: {Input}",
                toolName, JsonSerializer.Serialize(input));

            var result = toolName switch
            {
                // Browser Tools
                "navigate_to_url" => await _browserTools.NavigateToUrlAsync(input, cancellationToken),
                "click_element" => await _browserTools.ClickElementAsync(input, cancellationToken),
                "type_text" => await _browserTools.TypeTextAsync(input, cancellationToken),
                "get_page_content" => await _browserTools.GetPageContentAsync(input, cancellationToken),
                "take_screenshot" => await _browserTools.TakeScreenshotAsync(input, cancellationToken),
                "wait_for_user_input" => await _browserTools.WaitForUserInputAsync(input, cancellationToken),

                // Azure Tools
                "get_azure_invoices" => await _azureTools.GetAzureInvoicesAsync(input, cancellationToken),

                // Excel Tools
                "read_excel_sheet" => await _excelTools.ReadExcelSheetAsync(input, cancellationToken),
                "write_excel_row" => await _excelTools.WriteExcelRowAsync(input, cancellationToken),
                "find_unmatched_transactions" => await _excelTools.FindUnmatchedTransactionsAsync(input, cancellationToken),

                _ => throw new NotSupportedException($"Unknown tool: {toolName}")
            };

            _logger.LogInformation("Tool {ToolName} completed successfully", toolName);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing tool {ToolName}", toolName);
            throw;
        }
    }
}
