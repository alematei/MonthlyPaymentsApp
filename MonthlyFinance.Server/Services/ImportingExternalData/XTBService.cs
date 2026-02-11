using ClosedXML.Excel;
using MonthlyFinance.Server.Models;
using System.Globalization;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface IXTBService
{
    Task<XtbImportResult> ImportFromExcelAsync(Stream fileStream, CancellationToken cancellationToken = default);
    Task<XtbImportResult> ImportFromExcelAsync(string filePath, CancellationToken cancellationToken = default);

    // Filter operations
    List<XtbCashOperation> GetDeposits(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetWithdrawals(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetStockPurchases(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetStockSales(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetInterestPayments(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetDividends(List<XtbCashOperation> operations);
    List<XtbCashOperation> GetTransfers(List<XtbCashOperation> operations);

    // Group by symbol
    Dictionary<string, List<XtbCashOperation>> GroupBySymbol(List<XtbCashOperation> operations);

    // Group by month
    Dictionary<string, List<XtbCashOperation>> GroupByMonth(List<XtbCashOperation> operations);
}

public class XTBService(ILogger<XTBService> logger) : IXTBService
{
    private readonly ILogger<XTBService> _logger = logger;

    public async Task<XtbImportResult> ImportFromExcelAsync(string filePath, CancellationToken cancellationToken = default)
    {
        using var fileStream = File.OpenRead(filePath);
        return await ImportFromExcelAsync(fileStream, cancellationToken);
    }

    public Task<XtbImportResult> ImportFromExcelAsync(Stream fileStream, CancellationToken cancellationToken = default)
    {
        var result = new XtbImportResult();

        try
        {
            using var workbook = new XLWorkbook(fileStream);

            // Find the sheet containing CASH OPERATION HISTORY
            IXLWorksheet? cashOperationSheet = null;

            foreach (var sheet in workbook.Worksheets)
            {
                // Look for the sheet or section containing "CASH OPERATION HISTORY"
                var firstCell = sheet.CellsUsed()
                    .FirstOrDefault(c => c.GetString().Contains("CASH OPERATION HISTORY", StringComparison.OrdinalIgnoreCase));

                if (firstCell != null)
                {
                    cashOperationSheet = sheet;
                    break;
                }
            }

            // If not found in a specific sheet, try the first sheet
            if (cashOperationSheet == null && workbook.Worksheets.Any())
            {
                cashOperationSheet = workbook.Worksheets.First();
            }

            if (cashOperationSheet == null)
            {
                result.Success = false;
                result.ErrorMessage = "No worksheet found in the Excel file";
                return Task.FromResult(result);
            }

            // Parse account summary from header
            result.AccountSummary = ParseAccountSummary(cashOperationSheet);

            // Find the CASH OPERATION HISTORY section and parse it
            result.CashOperations = ParseCashOperations(cashOperationSheet);

            result.Success = true;
            _logger.LogInformation("Successfully imported {Count} cash operations from XTB Excel file",
                result.CashOperations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import XTB Excel file");
            result.Success = false;
            result.ErrorMessage = $"Failed to import file: {ex.Message}";
        }

        return Task.FromResult(result);
    }

    private XtbAccountSummary? ParseAccountSummary(IXLWorksheet sheet)
    {
        try
        {
            var summary = new XtbAccountSummary();

            // Look for account info in the first few rows
            for (int row = 1; row <= 10; row++)
            {
                for (int col = 1; col <= 10; col++)
                {
                    var cell = sheet.Cell(row, col);
                    var value = cell.GetString().Trim();

                    // Look for specific labels and get adjacent values
                    if (value.Equals("Account", StringComparison.OrdinalIgnoreCase))
                    {
                        var nextCell = sheet.Cell(row, col + 1);
                        if (long.TryParse(nextCell.GetString(), out var accountNum))
                            summary.AccountNumber = accountNum;
                    }
                    else if (value.Equals("Currency", StringComparison.OrdinalIgnoreCase))
                    {
                        summary.Currency = sheet.Cell(row, col + 1).GetString().Trim();
                    }
                    else if (value.Equals("Balance", StringComparison.OrdinalIgnoreCase))
                    {
                        if (TryParseDecimal(sheet.Cell(row + 1, col).GetString(), out var balance))
                            summary.Balance = balance;
                    }
                    else if (value.Equals("Equity", StringComparison.OrdinalIgnoreCase))
                    {
                        if (TryParseDecimal(sheet.Cell(row + 1, col).GetString(), out var equity))
                            summary.Equity = equity;
                    }
                    else if (value.Contains("Name and surname", StringComparison.OrdinalIgnoreCase))
                    {
                        summary.AccountHolder = sheet.Cell(row + 1, col).GetString().Trim();
                    }
                }
            }

            return summary;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse account summary");
            return null;
        }
    }

    private List<XtbCashOperation> ParseCashOperations(IXLWorksheet sheet)
    {
        var operations = new List<XtbCashOperation>();

        try
        {
            // Find the header row for CASH OPERATION HISTORY
            int headerRow = -1;
            int startCol = 1;

            // Look for the header row containing "ID", "Type", "Time", etc.
            foreach (var row in sheet.RowsUsed())
            {
                var cells = row.CellsUsed().ToList();
                var cellValues = cells.Select(c => c.GetString().Trim().ToLowerInvariant()).ToList();

                // Check if this row contains the header columns
                if (cellValues.Contains("id") && cellValues.Contains("type") &&
                    (cellValues.Contains("time") || cellValues.Contains("date")))
                {
                    headerRow = row.RowNumber();

                    // Find the starting column
                    for (int i = 0; i < cellValues.Count; i++)
                    {
                        if (cellValues[i] == "id")
                        {
                            startCol = cells[i].Address.ColumnNumber;
                            break;
                        }
                    }
                    break;
                }
            }

            if (headerRow == -1)
            {
                _logger.LogWarning("Could not find CASH OPERATION HISTORY header row");
                return operations;
            }

            // Parse column indices from header
            var columnMap = new Dictionary<string, int>();
            var headerRowObj = sheet.Row(headerRow);

            for (int col = startCol; col <= sheet.LastColumnUsed()?.ColumnNumber(); col++)
            {
                var headerValue = sheet.Cell(headerRow, col).GetString().Trim().ToLowerInvariant();
                if (!string.IsNullOrEmpty(headerValue) && !columnMap.ContainsKey(headerValue))
                {
                    columnMap[headerValue] = col;
                }
            }

            _logger.LogDebug("Found columns: {Columns}", string.Join(", ", columnMap.Keys));

            // Parse data rows
            int dataRow = headerRow + 1;
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? headerRow;

            while (dataRow <= lastRow)
            {
                var idCell = sheet.Cell(dataRow, columnMap.GetValueOrDefault("id", startCol));
                var idValue = idCell.GetString().Trim();

                // Stop if we hit "Total" or empty ID
                if (string.IsNullOrEmpty(idValue) ||
                    idValue.Equals("Total", StringComparison.OrdinalIgnoreCase))
                {
                    // Check if there's another section after (multiple CASH OPERATION tables)
                    var foundNewSection = false;
                    for (int searchRow = dataRow + 1; searchRow <= Math.Min(dataRow + 20, lastRow); searchRow++)
                    {
                        var searchCell = sheet.Cell(searchRow, columnMap.GetValueOrDefault("id", startCol));
                        if (long.TryParse(searchCell.GetString().Trim(), out _))
                        {
                            dataRow = searchRow;
                            foundNewSection = true;
                            break;
                        }
                    }

                    if (!foundNewSection)
                        break;

                    continue;
                }

                // Parse the operation
                if (long.TryParse(idValue, out var id))
                {
                    var operation = new XtbCashOperation
                    {
                        Id = id,
                        Type = GetCellValue(sheet, dataRow, columnMap, "type"),
                        Comment = GetCellValue(sheet, dataRow, columnMap, "comment"),
                        Symbol = GetCellValue(sheet, dataRow, columnMap, "symbol")
                    };

                    // Parse time
                    var timeValue = GetCellValue(sheet, dataRow, columnMap, "time");
                    if (string.IsNullOrEmpty(timeValue))
                        timeValue = GetCellValue(sheet, dataRow, columnMap, "date");

                    if (DateTime.TryParse(timeValue, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                    {
                        operation.Time = time;
                    }
                    else if (DateTime.TryParseExact(timeValue, new[] { "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
                    {
                        operation.Time = time;
                    }

                    // Parse amount
                    var amountValue = GetCellValue(sheet, dataRow, columnMap, "amount");
                    if (TryParseDecimal(amountValue, out var amount))
                    {
                        operation.Amount = amount;
                    }

                    // Only add if we have valid data
                    if (operation.Id > 0 && operation.Time != DateTime.MinValue)
                    {
                        operations.Add(operation);
                    }
                }

                dataRow++;
            }

            _logger.LogInformation("Parsed {Count} cash operations", operations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error parsing cash operations");
        }

        return operations;
    }

    private string GetCellValue(IXLWorksheet sheet, int row, Dictionary<string, int> columnMap, string columnName)
    {
        if (!columnMap.TryGetValue(columnName, out var col))
            return string.Empty;

        return sheet.Cell(row, col).GetString().Trim();
    }

    private static bool TryParseDecimal(string value, out decimal result)
    {
        result = 0;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        // Remove currency symbols and whitespace
        value = value.Replace("USD", "").Replace("EUR", "").Replace("$", "").Replace("€", "").Trim();

        // Try parsing with invariant culture first
        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
            return true;

        // Try with current culture
        if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.CurrentCulture, out result))
            return true;

        return false;
    }

    // Filter methods
    public List<XtbCashOperation> GetDeposits(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.Deposit).ToList();

    public List<XtbCashOperation> GetWithdrawals(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.Withdrawal).ToList();

    public List<XtbCashOperation> GetStockPurchases(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.StockPurchase).ToList();

    public List<XtbCashOperation> GetStockSales(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.StockSale).ToList();

    public List<XtbCashOperation> GetInterestPayments(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.FreeFundsInterest).ToList();

    public List<XtbCashOperation> GetDividends(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.Dividend).ToList();

    public List<XtbCashOperation> GetTransfers(List<XtbCashOperation> operations)
        => operations.Where(o => o.OperationType == XtbCashOperationType.SubaccountTransfer).ToList();

    public Dictionary<string, List<XtbCashOperation>> GroupBySymbol(List<XtbCashOperation> operations)
    {
        return operations
            .Where(o => !string.IsNullOrEmpty(o.Symbol))
            .GroupBy(o => o.Symbol!)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    public Dictionary<string, List<XtbCashOperation>> GroupByMonth(List<XtbCashOperation> operations)
    {
        return operations
            .GroupBy(o => o.Time.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}
