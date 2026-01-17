using System.Text.Json;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.ResourceManager.CostManagement;

namespace FinancialAgent.Tools;

public class AzureTools
{
    private readonly ILogger<AzureTools> _logger;
    private readonly ArmClient? _armClient;

    public AzureTools(IConfiguration configuration, ILogger<AzureTools> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        try
        {
            // Use DefaultAzureCredential which tries multiple auth methods:
            // 1. Environment variables
            // 2. Managed Identity
            // 3. Azure CLI
            // 4. Interactive browser (fallback)
            var credential = new DefaultAzureCredential();
            _armClient = new ArmClient(credential);

            _logger.LogInformation("Azure ARM client initialized");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize Azure client");
        }
    }

    public async Task<string> GetAzureInvoicesAsync(object input, CancellationToken cancellationToken)
    {
        if (_armClient == null)
        {
            return "Error: Azure client not initialized. Check Azure credentials.";
        }

        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<GetInvoicesInput>(json)
            ?? throw new ArgumentException("Invalid input for get_azure_invoices");

        _logger.LogInformation("Getting Azure invoices from {StartDate} to {EndDate}",
            data.StartDate, data.EndDate);

        try
        {
            // This is a simplified implementation
            // In production, you'd query the Cost Management API for actual invoice data
            // For now, return a placeholder

            var result = new
            {
                startDate = data.StartDate,
                endDate = data.EndDate,
                invoices = new[]
                {
                    new
                    {
                        date = DateTime.Parse(data.StartDate),
                        vendor = "Microsoft Azure",
                        amount = 0.0m,
                        invoiceNumber = "PLACEHOLDER",
                        description = "Azure Cost Management API integration pending full implementation",
                        note = "To get actual invoice data, you need to configure Azure Cost Management exports or use the Billing API"
                    }
                },
                note = "This is a placeholder. Full Azure Cost Management API integration requires subscription access and proper configuration."
            };

            return JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving Azure invoices");
            return $"Error: {ex.Message}";
        }
    }

    // Input DTOs
    private class GetInvoicesInput
    {
        public string StartDate { get; set; } = string.Empty;
        public string EndDate { get; set; } = string.Empty;
    }
}
