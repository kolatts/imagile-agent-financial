using ClosedXML.Excel;

Console.WriteLine("Creating Excel template for Financial Agent...");
Console.WriteLine();

// Get accounting path from environment variable or use default
var accountingPath = Environment.GetEnvironmentVariable("ACCOUNTING_FOLDER_PATH")
    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "OneDrive - Imagile", "Accounting");

// Create directory if it doesn't exist
Directory.CreateDirectory(accountingPath);
var excelPath = Path.Combine(accountingPath, "expense-tracker.xlsx");

Console.WriteLine($"Target location: {excelPath}");

using var workbook = new XLWorkbook();

// Sheet 1: Transactions
var transactionsSheet = workbook.Worksheets.Add("Transactions");
transactionsSheet.Cell("A1").Value = "Date";
transactionsSheet.Cell("B1").Value = "Description";
transactionsSheet.Cell("C1").Value = "Amount";
transactionsSheet.Cell("D1").Value = "Category";
transactionsSheet.Cell("E1").Value = "Source";

// Format headers
var transactionsHeader = transactionsSheet.Range("A1:E1");
transactionsHeader.Style.Font.Bold = true;
transactionsHeader.Style.Fill.BackgroundColor = XLColor.LightBlue;
transactionsHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

// Auto-fit columns
transactionsSheet.Columns().AdjustToContents();

Console.WriteLine("  ✓ Created 'Transactions' sheet");

// Sheet 2: Invoices
var invoicesSheet = workbook.Worksheets.Add("Invoices");
invoicesSheet.Cell("A1").Value = "Date";
invoicesSheet.Cell("B1").Value = "Vendor";
invoicesSheet.Cell("C1").Value = "Amount";
invoicesSheet.Cell("D1").Value = "InvoiceNumber";
invoicesSheet.Cell("E1").Value = "FilePath";

var invoicesHeader = invoicesSheet.Range("A1:E1");
invoicesHeader.Style.Font.Bold = true;
invoicesHeader.Style.Fill.BackgroundColor = XLColor.LightGreen;
invoicesHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

invoicesSheet.Columns().AdjustToContents();

Console.WriteLine("  ✓ Created 'Invoices' sheet");

// Sheet 3: Unmatched
var unmatchedSheet = workbook.Worksheets.Add("Unmatched");
unmatchedSheet.Cell("A1").Value = "Date";
unmatchedSheet.Cell("B1").Value = "Description";
unmatchedSheet.Cell("C1").Value = "Amount";
unmatchedSheet.Cell("D1").Value = "Category";
unmatchedSheet.Cell("E1").Value = "Source";
unmatchedSheet.Cell("F1").Value = "Note";

var unmatchedHeader = unmatchedSheet.Range("A1:F1");
unmatchedHeader.Style.Font.Bold = true;
unmatchedHeader.Style.Fill.BackgroundColor = XLColor.LightCoral;
unmatchedHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

unmatchedSheet.Columns().AdjustToContents();

Console.WriteLine("  ✓ Created 'Unmatched' sheet");

// Sheet 4: Summary
var summarySheet = workbook.Worksheets.Add("Summary");
summarySheet.Cell("A1").Value = "Summary Statistics";
summarySheet.Cell("A1").Style.Font.Bold = true;
summarySheet.Cell("A1").Style.Font.FontSize = 14;

summarySheet.Cell("A3").Value = "Period";
summarySheet.Cell("B3").Value = "Total Transactions";
summarySheet.Cell("C3").Value = "Total Invoices";
summarySheet.Cell("D3").Value = "Unmatched Count";
summarySheet.Cell("E3").Value = "Total Amount";

var summaryHeader = summarySheet.Range("A3:E3");
summaryHeader.Style.Font.Bold = true;
summaryHeader.Style.Fill.BackgroundColor = XLColor.LightYellow;
summaryHeader.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

// Add sample summary row
summarySheet.Cell("A4").Value = "Current Week";
summarySheet.Cell("B4").Value = 0;
summarySheet.Cell("C4").Value = 0;
summarySheet.Cell("D4").Value = 0;
summarySheet.Cell("E4").Value = "$0.00";

summarySheet.Columns().AdjustToContents();

Console.WriteLine("  ✓ Created 'Summary' sheet");

// Save the workbook
try
{
    workbook.SaveAs(excelPath);
    Console.WriteLine();
    Console.WriteLine($"✓ Excel template created successfully!");
    Console.WriteLine($"  Location: {excelPath}");
    Console.WriteLine();
    Console.WriteLine("Template includes 4 sheets:");
    Console.WriteLine("  - Transactions: Bank and financial transactions");
    Console.WriteLine("  - Invoices: Invoice records from Claude.ai and Azure");
    Console.WriteLine("  - Unmatched: Transactions without matching invoices");
    Console.WriteLine("  - Summary: Weekly/monthly statistics");
}
catch (Exception ex)
{
    Console.WriteLine();
    Console.WriteLine($"✗ Error saving Excel file: {ex.Message}");
    Console.WriteLine();
    if (ex.Message.Contains("being used by another process"))
    {
        Console.WriteLine("The file may be open in Excel. Please close it and try again.");
    }
    Environment.Exit(1);
}
