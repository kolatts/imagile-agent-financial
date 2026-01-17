namespace FinancialAgent.Models;

public static class ToolDefinitions
{
    public static List<ClaudeTool> GetAllTools()
    {
        return new List<ClaudeTool>
        {
            // Browser Tools
            NavigateToUrl,
            ClickElement,
            TypeText,
            GetPageContent,
            TakeScreenshot,
            WaitForUserInput,

            // Azure API Tools
            GetAzureInvoices,

            // Excel Tools
            ReadExcelSheet,
            WriteExcelRow,
            FindUnmatchedTransactions
        };
    }

    // Browser Tools (Playwright - headed mode)
    public static readonly ClaudeTool NavigateToUrl = new()
    {
        Name = "navigate_to_url",
        Description = "Navigate the visible browser to a specific URL. Use this to access banking portals, invoice pages, etc.",
        InputSchema = new ToolInputSchema
        {
            Type = "object",
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["url"] = new() { Type = "string", Description = "The full URL to navigate to (e.g., https://www.usbank.com)" }
            },
            Required = new List<string> { "url" }
        }
    };

    public static readonly ClaudeTool ClickElement = new()
    {
        Name = "click_element",
        Description = "Click on an element in the browser using a CSS selector. Use this to click buttons, links, etc.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["selector"] = new() { Type = "string", Description = "CSS selector for the element to click (e.g., '#login-button', 'button[type=submit]')" }
            },
            Required = new List<string> { "selector" }
        }
    };

    public static readonly ClaudeTool TypeText = new()
    {
        Name = "type_text",
        Description = "Type text into an input field in the browser. Use this for usernames, passwords, search fields, etc.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["selector"] = new() { Type = "string", Description = "CSS selector for the input element" },
                ["text"] = new() { Type = "string", Description = "The text to type into the field" },
                ["press_enter"] = new() { Type = "boolean", Description = "Whether to press Enter after typing (default: false)" }
            },
            Required = new List<string> { "selector", "text" }
        }
    };

    public static readonly ClaudeTool GetPageContent = new()
    {
        Name = "get_page_content",
        Description = "Extract text content from the current page or a specific element. Use this to read information from pages.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["selector"] = new() { Type = "string", Description = "Optional CSS selector to get content from specific element. If not provided, gets full page text." }
            },
            Required = new List<string>()
        }
    };

    public static readonly ClaudeTool TakeScreenshot = new()
    {
        Name = "take_screenshot",
        Description = "Take a screenshot of the current browser page. Use this to analyze page layout or verify you're on the correct page.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["full_page"] = new() { Type = "boolean", Description = "Whether to capture the full page or just the visible viewport (default: false)" }
            },
            Required = new List<string>()
        }
    };

    public static readonly ClaudeTool WaitForUserInput = new()
    {
        Name = "wait_for_user_input",
        Description = "Pause execution and wait for the user to complete MFA or other interactive steps in the visible browser. Use this when you encounter MFA prompts.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["message"] = new() { Type = "string", Description = "Message to display to the user explaining what action is needed" },
                ["timeout_seconds"] = new() { Type = "number", Description = "How long to wait for user input (default: 120 seconds)" }
            },
            Required = new List<string> { "message" }
        }
    };

    // Azure API Tools
    public static readonly ClaudeTool GetAzureInvoices = new()
    {
        Name = "get_azure_invoices",
        Description = "Retrieve Azure invoices using the Azure Cost Management API. Returns invoice data including amounts, dates, and invoice IDs.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["start_date"] = new() { Type = "string", Description = "Start date for invoice query (format: YYYY-MM-DD)" },
                ["end_date"] = new() { Type = "string", Description = "End date for invoice query (format: YYYY-MM-DD)" }
            },
            Required = new List<string> { "start_date", "end_date" }
        }
    };

    // Excel Tools
    public static readonly ClaudeTool ReadExcelSheet = new()
    {
        Name = "read_excel_sheet",
        Description = "Read data from a specific sheet in the Excel expense tracker workbook.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["sheet_name"] = new()
                {
                    Type = "string",
                    Description = "Name of the sheet to read",
                    Enum = new List<string> { "Transactions", "Invoices", "Unmatched", "Summary" }
                },
                ["start_row"] = new() { Type = "number", Description = "Optional: row number to start reading from (default: 1)" },
                ["max_rows"] = new() { Type = "number", Description = "Optional: maximum number of rows to read (default: 1000)" }
            },
            Required = new List<string> { "sheet_name" }
        }
    };

    public static readonly ClaudeTool WriteExcelRow = new()
    {
        Name = "write_excel_row",
        Description = "Append a new row of data to a specific sheet in the Excel workbook.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["sheet_name"] = new()
                {
                    Type = "string",
                    Description = "Name of the sheet to write to",
                    Enum = new List<string> { "Transactions", "Invoices", "Unmatched", "Summary" }
                },
                ["data"] = new() { Type = "object", Description = "Row data as key-value pairs matching column headers" }
            },
            Required = new List<string> { "sheet_name", "data" }
        }
    };

    public static readonly ClaudeTool FindUnmatchedTransactions = new()
    {
        Name = "find_unmatched_transactions",
        Description = "Compare bank transactions against invoices and identify transactions that don't have matching invoice records. This is the core reconciliation function.",
        InputSchema = new ToolInputSchema
        {
            Properties = new Dictionary<string, PropertyDefinition>
            {
                ["tolerance_cents"] = new() { Type = "number", Description = "Amount tolerance in cents for matching (default: 100, meaning $1.00)" }
            },
            Required = new List<string>()
        }
    };
}
