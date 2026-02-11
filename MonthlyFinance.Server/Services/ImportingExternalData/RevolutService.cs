using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface IRevolutService
{
    Task<RevolutImportResult> ImportFromCsvAsync(Stream fileStream, CancellationToken cancellationToken = default);
    Task<RevolutImportResult> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default);

    // Filter operations
    List<RevolutOperation> GetTransfers(List<RevolutOperation> operations);
    List<RevolutOperation> GetCardPayments(List<RevolutOperation> operations);
    List<RevolutOperation> GetExchanges(List<RevolutOperation> operations);
    List<RevolutOperation> GetATMWithdrawals(List<RevolutOperation> operations);
    List<RevolutOperation> GetTopups(List<RevolutOperation> operations);
    List<RevolutOperation> GetCharges(List<RevolutOperation> operations);

    // Filter by currency
    List<RevolutOperation> GetByCurrency(List<RevolutOperation> operations, string currency);

    // Group by month
    Dictionary<string, List<RevolutOperation>> GroupByMonth(List<RevolutOperation> operations);

    // Group by description (for recurring payments)
    Dictionary<string, List<RevolutOperation>> GroupByDescription(List<RevolutOperation> operations);
}

public class RevolutService : BaseCsvParserService, IRevolutService
{
    public RevolutService(ILogger<RevolutService> logger) : base(logger)
    {
    }

    public async Task<RevolutImportResult> ImportFromCsvAsync(string filePath, CancellationToken cancellationToken = default)
    {
        using var fileStream = File.OpenRead(filePath);
        return await ImportFromCsvAsync(fileStream, cancellationToken);
    }

    public async Task<RevolutImportResult> ImportFromCsvAsync(Stream fileStream, CancellationToken cancellationToken = default)
    {
        var result = new RevolutImportResult();

        try
        {
            using var reader = new StreamReader(fileStream);
            var content = await reader.ReadToEndAsync(cancellationToken);
            var lines = content.Split('\n', StringSplitOptions.RemoveEmptyEntries);

            if (lines.Length == 0)
            {
                result.Success = false;
                result.ErrorMessage = "CSV file is empty";
                return result;
            }

            // Use base class methods for parsing
            var header = ParseCsvLine(lines[0]);
            var columnMap = BuildColumnMap(header);

            _logger.LogDebug("Found columns: {Columns}", string.Join(", ", columnMap.Keys));

            // Parse data rows
            for (int i = 1; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (string.IsNullOrEmpty(line))
                    continue;

                try
                {
                    var values = ParseCsvLine(line);
                    var operation = ParseOperation(values, columnMap);

                    if (operation != null)
                    {
                        result.Operations.Add(operation);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse line {LineNumber}: {Line}", i + 1, line);
                }
            }

            result.Success = true;
            _logger.LogInformation("Successfully imported {Count} operations from Revolut CSV file",
                result.Operations.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import Revolut CSV file");
            result.Success = false;
            result.ErrorMessage = $"Failed to import file: {ex.Message}";
        }

        return result;
    }

    private RevolutOperation? ParseOperation(string[] values, Dictionary<string, int> columnMap)
    {
        var operation = new RevolutOperation();

        // Use base class GetValue method
        operation.Type = GetValue(values, columnMap, "Type") ?? string.Empty;
        operation.Product = GetValue(values, columnMap, "Product") ?? string.Empty;
        operation.Description = GetValue(values, columnMap, "Description") ?? string.Empty;
        operation.Currency = GetValue(values, columnMap, "Currency") ?? string.Empty;
        operation.State = GetValue(values, columnMap, "State") ?? string.Empty;

        // Parse dates using base class method
        var startedDateStr = GetValue(values, columnMap, "Started Date");
        if (TryParseDateMultiFormat(startedDateStr ?? "", out var startedDate))
        {
            operation.StartedDate = startedDate;
        }

        var completedDateStr = GetValue(values, columnMap, "Completed Date");
        if (TryParseDateMultiFormat(completedDateStr ?? "", out var completedDate))
        {
            operation.CompletedDate = completedDate;
        }

        // Parse amounts using base class method
        var amountStr = GetValue(values, columnMap, "Amount");
        if (TryParseDecimal(amountStr, out var amount))
        {
            operation.Amount = amount;
        }

        var feeStr = GetValue(values, columnMap, "Fee");
        if (TryParseDecimal(feeStr, out var fee))
        {
            operation.Fee = fee;
        }

        var balanceStr = GetValue(values, columnMap, "Balance");
        if (TryParseDecimal(balanceStr, out var balance))
        {
            operation.Balance = balance;
        }

        // Only return if we have valid data
        if (string.IsNullOrEmpty(operation.Type) || operation.StartedDate == DateTime.MinValue)
        {
            return null;
        }

        return operation;
    }

    // Filter methods
    public List<RevolutOperation> GetTransfers(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.Transfer).ToList();

    public List<RevolutOperation> GetCardPayments(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.CardPayment).ToList();

    public List<RevolutOperation> GetExchanges(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.Exchange).ToList();

    public List<RevolutOperation> GetATMWithdrawals(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.ATM).ToList();

    public List<RevolutOperation> GetTopups(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.Topup).ToList();

    public List<RevolutOperation> GetCharges(List<RevolutOperation> operations)
        => operations.Where(o => o.OperationType == RevolutOperationType.Charge).ToList();

    public List<RevolutOperation> GetByCurrency(List<RevolutOperation> operations, string currency)
        => operations.Where(o => o.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase)).ToList();

    public Dictionary<string, List<RevolutOperation>> GroupByMonth(List<RevolutOperation> operations)
    {
        return operations
            .GroupBy(o => o.StartedDate.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    public Dictionary<string, List<RevolutOperation>> GroupByDescription(List<RevolutOperation> operations)
    {
        return operations
            .Where(o => !string.IsNullOrEmpty(o.Description))
            .GroupBy(o => o.Description)
            .OrderByDescending(g => g.Count())
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}
