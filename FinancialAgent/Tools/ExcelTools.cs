using System.Text.Json;
using ClosedXML.Excel;

namespace FinancialAgent.Tools;

public class ExcelTools
{
    private readonly string _excelFilePath;
    private readonly ILogger<ExcelTools> _logger;

    public ExcelTools(IConfiguration configuration, ILogger<ExcelTools> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var accountingPath = configuration["ACCOUNTING_PATH"] ?? "/accounting";
        var excelFile = configuration["EXCEL_FILE"] ?? "expense-tracker.xlsx";
        _excelFilePath = Path.Combine(accountingPath, excelFile);

        _logger.LogInformation("Excel file path: {Path}", _excelFilePath);
    }

    public async Task<string> ReadExcelSheetAsync(object input, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<ReadSheetInput>(json)
            ?? throw new ArgumentException("Invalid input for read_excel_sheet");

        _logger.LogInformation("Reading sheet: {SheetName}", data.SheetName);

        if (!File.Exists(_excelFilePath))
        {
            return $"Error: Excel file not found at {_excelFilePath}";
        }

        using var workbook = new XLWorkbook(_excelFilePath);

        if (!workbook.Worksheets.Contains(data.SheetName))
        {
            return $"Error: Sheet '{data.SheetName}' not found in workbook";
        }

        var worksheet = workbook.Worksheet(data.SheetName);
        var startRow = data.StartRow ?? 1;
        var maxRows = data.MaxRows ?? 1000;

        var result = new List<Dictionary<string, string>>();
        var headerRow = worksheet.Row(startRow);
        var headers = new List<string>();

        // Get headers from first row
        for (int col = 1; col <= headerRow.CellsUsed().Count(); col++)
        {
            headers.Add(headerRow.Cell(col).GetString());
        }

        // Read data rows
        var rowsRead = 0;
        for (int row = startRow + 1; row <= worksheet.LastRowUsed()?.RowNumber() && rowsRead < maxRows; row++)
        {
            var rowData = new Dictionary<string, string>();
            var currentRow = worksheet.Row(row);

            for (int col = 0; col < headers.Count; col++)
            {
                var cellValue = currentRow.Cell(col + 1).GetString();
                rowData[headers[col]] = cellValue;
            }

            result.Add(rowData);
            rowsRead++;
        }

        return JsonSerializer.Serialize(new
        {
            sheet = data.SheetName,
            rowCount = result.Count,
            data = result
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    public async Task<string> WriteExcelRowAsync(object input, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<WriteRowInput>(json)
            ?? throw new ArgumentException("Invalid input for write_excel_row");

        _logger.LogInformation("Writing row to sheet: {SheetName}", data.SheetName);

        if (!File.Exists(_excelFilePath))
        {
            return $"Error: Excel file not found at {_excelFilePath}";
        }

        using var workbook = new XLWorkbook(_excelFilePath);

        if (!workbook.Worksheets.Contains(data.SheetName))
        {
            return $"Error: Sheet '{data.SheetName}' not found in workbook";
        }

        var worksheet = workbook.Worksheet(data.SheetName);
        var headerRow = worksheet.Row(1);
        var headers = new List<string>();

        // Get headers
        for (int col = 1; col <= headerRow.CellsUsed().Count(); col++)
        {
            headers.Add(headerRow.Cell(col).GetString());
        }

        // Find next empty row
        var nextRow = (worksheet.LastRowUsed()?.RowNumber() ?? 1) + 1;
        var newRow = worksheet.Row(nextRow);

        // Write data based on headers
        var rowDataDict = JsonSerializer.Deserialize<Dictionary<string, object>>(data.Data.ToString()!)
            ?? new Dictionary<string, object>();

        for (int col = 0; col < headers.Count; col++)
        {
            var header = headers[col];
            if (rowDataDict.ContainsKey(header))
            {
                newRow.Cell(col + 1).Value = rowDataDict[header]?.ToString() ?? "";
            }
        }

        workbook.Save();

        return $"Successfully wrote row to {data.SheetName} at row {nextRow}";
    }

    public async Task<string> FindUnmatchedTransactionsAsync(object input, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(input);
        var data = JsonSerializer.Deserialize<FindUnmatchedInput>(json);

        var toleranceCents = data?.ToleranceCents ?? 100;

        _logger.LogInformation("Finding unmatched transactions with tolerance: ${Tolerance}", toleranceCents / 100.0);

        if (!File.Exists(_excelFilePath))
        {
            return $"Error: Excel file not found at {_excelFilePath}";
        }

        using var workbook = new XLWorkbook(_excelFilePath);

        if (!workbook.Worksheets.Contains("Transactions") || !workbook.Worksheets.Contains("Invoices"))
        {
            return "Error: Required sheets (Transactions, Invoices) not found";
        }

        var transactionsSheet = workbook.Worksheet("Transactions");
        var invoicesSheet = workbook.Worksheet("Invoices");

        // Read transactions
        var transactions = ReadSheetData(transactionsSheet);
        var invoices = ReadSheetData(invoicesSheet);

        // Find unmatched transactions
        var unmatched = new List<Dictionary<string, string>>();

        foreach (var transaction in transactions)
        {
            if (!transaction.TryGetValue("Amount", out var amountStr))
                continue;

            if (!decimal.TryParse(amountStr, out var transactionAmount))
                continue;

            // Try to find matching invoice
            var hasMatch = invoices.Any(invoice =>
            {
                if (!invoice.TryGetValue("Amount", out var invAmountStr))
                    return false;

                if (!decimal.TryParse(invAmountStr, out var invoiceAmount))
                    return false;

                var difference = Math.Abs(transactionAmount - invoiceAmount);
                return difference * 100 <= toleranceCents;
            });

            if (!hasMatch)
            {
                unmatched.Add(transaction);
            }
        }

        // Write unmatched to Unmatched sheet
        if (workbook.Worksheets.Contains("Unmatched"))
        {
            var unmatchedSheet = workbook.Worksheet("Unmatched");
            unmatchedSheet.Clear();

            // Write headers
            if (unmatched.Any())
            {
                var headers = unmatched.First().Keys.ToList();
                for (int i = 0; i < headers.Count; i++)
                {
                    unmatchedSheet.Cell(1, i + 1).Value = headers[i];
                }

                // Write data
                for (int row = 0; row < unmatched.Count; row++)
                {
                    for (int col = 0; col < headers.Count; col++)
                    {
                        var value = unmatched[row][headers[col]];
                        unmatchedSheet.Cell(row + 2, col + 1).Value = value;
                    }
                }
            }

            workbook.Save();
        }

        return JsonSerializer.Serialize(new
        {
            unmatchedCount = unmatched.Count,
            totalTransactions = transactions.Count,
            unmatchedTransactions = unmatched
        }, new JsonSerializerOptions { WriteIndented = true });
    }

    private List<Dictionary<string, string>> ReadSheetData(IXLWorksheet worksheet)
    {
        var result = new List<Dictionary<string, string>>();
        var headerRow = worksheet.Row(1);
        var headers = new List<string>();

        for (int col = 1; col <= headerRow.CellsUsed().Count(); col++)
        {
            headers.Add(headerRow.Cell(col).GetString());
        }

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
        for (int row = 2; row <= lastRow; row++)
        {
            var rowData = new Dictionary<string, string>();
            for (int col = 0; col < headers.Count; col++)
            {
                rowData[headers[col]] = worksheet.Cell(row, col + 1).GetString();
            }
            result.Add(rowData);
        }

        return result;
    }

    // Input DTOs
    private class ReadSheetInput
    {
        public string SheetName { get; set; } = string.Empty;
        public int? StartRow { get; set; }
        public int? MaxRows { get; set; }
    }

    private class WriteRowInput
    {
        public string SheetName { get; set; } = string.Empty;
        public object Data { get; set; } = new();
    }

    private class FindUnmatchedInput
    {
        public int? ToleranceCents { get; set; }
    }
}
