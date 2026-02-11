using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using CsvHelper;
using CsvHelper.Configuration;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

/// <summary>
/// Base service for parsing CSV bank statements
/// </summary>
public abstract class BaseCsvParserService
{
    protected readonly ILogger _logger;

    protected BaseCsvParserService(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Parse CSV content using the specified template
    /// </summary>
    public CsvImportResult ParseCsv(string csvContent, BankStatementTemplate template)
    {
        var result = new CsvImportResult();
        var transactions = new List<ParsedTransaction>();

        try
        {
            using var reader = new StringReader(csvContent);

            var config = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                Delimiter = template.Delimiter,
                HasHeaderRecord = template.HasHeaderRow,
                BadDataFound = null,
                MissingFieldFound = null
            };

            using var csv = new CsvReader(reader, config);

            // Skip initial rows if needed
            for (int i = 0; i < template.SkipRows; i++)
            {
                csv.Read();
            }

            // Read header if present
            string[]? headers = null;
            if (template.HasHeaderRow)
            {
                csv.Read();
                csv.ReadHeader();
                headers = csv.HeaderRecord;
            }

            int rowNumber = template.SkipRows + (template.HasHeaderRow ? 1 : 0);

            while (csv.Read())
            {
                rowNumber++;
                result.TotalRows++;

                try
                {
                    var transaction = ParseRow(csv, headers, template, rowNumber);

                    if (transaction.Error != null)
                    {
                        result.ErrorCount++;
                        result.Errors.Add($"Row {rowNumber}: {transaction.Error}");
                        continue;
                    }

                    // Apply filter
                    if (!PassesFilter(transaction, template.Filter))
                    {
                        result.SkippedCount++;
                        continue;
                    }

                    // Apply category rules
                    ApplyCategoryRules(transaction, template.CategoryRules);

                    transactions.Add(transaction);
                }
                catch (Exception ex)
                {
                    result.ErrorCount++;
                    result.Errors.Add($"Row {rowNumber}: {ex.Message}");
                }
            }

            result.Transactions = transactions;
            result.ImportedCount = transactions.Count;
            result.Success = result.ErrorCount == 0 || transactions.Count > 0;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Errors.Add($"Failed to parse CSV: {ex.Message}");
        }

        return result;
    }

    /// <summary>
    /// Parse CSV from a stream
    /// </summary>
    public async Task<CsvImportResult> ParseCsvAsync(Stream stream, BankStatementTemplate template)
    {
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();
        return ParseCsv(content, template);
    }

    protected ParsedTransaction ParseRow(CsvReader csv, string[]? headers, BankStatementTemplate template, int rowNumber)
    {
        var transaction = new ParsedTransaction { RowNumber = rowNumber };

        try
        {
            // Parse date
            var dateStr = GetColumnValue(csv, headers, template.DateColumn);
            if (string.IsNullOrWhiteSpace(dateStr))
            {
                transaction.Error = "Missing date";
                return transaction;
            }

            if (!TryParseDate(dateStr, template.DateFormat, out var date))
            {
                transaction.Error = $"Invalid date format: {dateStr}";
                return transaction;
            }
            transaction.Date = date;

            // Parse description
            transaction.Description = GetColumnValue(csv, headers, template.DescriptionColumn) ?? "Unknown";

            // Parse amount
            decimal amount;
            if (template.DebitColumn?.IsConfigured == true && template.CreditColumn?.IsConfigured == true)
            {
                // Separate debit/credit columns
                var debitStr = GetColumnValue(csv, headers, template.DebitColumn);
                var creditStr = GetColumnValue(csv, headers, template.CreditColumn);

                var debit = ParseAmount(debitStr, template);
                var credit = ParseAmount(creditStr, template);

                if (debit > 0)
                {
                    amount = debit;
                    transaction.IsExpense = true;
                }
                else if (credit > 0)
                {
                    amount = credit;
                    transaction.IsExpense = false;
                }
                else
                {
                    transaction.Error = "No amount found";
                    return transaction;
                }
            }
            else
            {
                // Single amount column
                var amountStr = GetColumnValue(csv, headers, template.AmountColumn);
                amount = ParseAmount(amountStr, template);

                if (template.NegativeAmountsAreExpenses)
                {
                    transaction.IsExpense = amount < 0;
                    amount = Math.Abs(amount);
                }
                else
                {
                    transaction.IsExpense = amount > 0;
                }
            }

            transaction.Amount = amount;

            // Parse currency if available
            if (template.CurrencyColumn?.IsConfigured == true)
            {
                var currency = GetColumnValue(csv, headers, template.CurrencyColumn);
                if (!string.IsNullOrWhiteSpace(currency))
                {
                    transaction.Currency = currency.ToUpper().Trim();
                }
            }
            else
            {
                transaction.Currency = template.DefaultCurrency;
            }
        }
        catch (Exception ex)
        {
            transaction.Error = ex.Message;
        }

        return transaction;
    }

    protected string? GetColumnValue(CsvReader csv, string[]? headers, ColumnMapping? mapping)
    {
        if (mapping == null || !mapping.IsConfigured)
            return null;

        if (mapping.Index.HasValue)
        {
            return csv.GetField(mapping.Index.Value);
        }

        if (!string.IsNullOrEmpty(mapping.Name) && headers != null)
        {
            return csv.GetField(mapping.Name);
        }

        return null;
    }

    protected bool TryParseDate(string dateStr, string format, out DateTime date)
    {
        // Try the specified format first
        if (DateTime.TryParseExact(dateStr.Trim(), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }

        // Try common formats as fallback
        string[] commonFormats = { "yyyy-MM-dd", "dd.MM.yyyy", "dd/MM/yyyy", "MM/dd/yyyy", "dd-MM-yyyy" };
        foreach (var fmt in commonFormats)
        {
            if (DateTime.TryParseExact(dateStr.Trim(), fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }
        }

        return DateTime.TryParse(dateStr.Trim(), out date);
    }

    protected decimal ParseAmount(string? amountStr, BankStatementTemplate template)
    {
        if (string.IsNullOrWhiteSpace(amountStr))
            return 0;

        // Clean the amount string
        var cleaned = amountStr.Trim();

        // Remove currency symbols and other non-numeric characters
        cleaned = Regex.Replace(cleaned, @"[^\d\-\+\.,]", "");

        // Handle decimal/thousands separators
        if (template.DecimalSeparator == "," && template.ThousandsSeparator == ".")
        {
            cleaned = cleaned.Replace(".", "").Replace(",", ".");
        }
        else if (template.ThousandsSeparator == ",")
        {
            cleaned = cleaned.Replace(",", "");
        }

        if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var amount))
        {
            return amount;
        }

        return 0;
    }

    protected bool PassesFilter(ParsedTransaction transaction, TransactionFilter? filter)
    {
        if (filter == null)
            return true;

        // Filter expenses only
        if (filter.ExpensesOnly && !transaction.IsExpense)
            return false;

        // Exclude descriptions
        if (filter.ExcludeDescriptions.Any(ex =>
            transaction.Description.Contains(ex, StringComparison.OrdinalIgnoreCase)))
            return false;

        // Amount range
        if (filter.MinAmount.HasValue && transaction.Amount < filter.MinAmount.Value)
            return false;

        if (filter.MaxAmount.HasValue && transaction.Amount > filter.MaxAmount.Value)
            return false;

        return true;
    }

    protected void ApplyCategoryRules(ParsedTransaction transaction, List<CategoryRule> rules)
    {
        foreach (var rule in rules)
        {
            bool matches;
            if (rule.IsRegex)
            {
                matches = Regex.IsMatch(transaction.Description, rule.Pattern, RegexOptions.IgnoreCase);
            }
            else
            {
                matches = transaction.Description.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);
            }

            if (matches)
            {
                transaction.Category = rule.Category;
                if (rule.IsMandatory.HasValue)
                {
                    transaction.IsMandatory = rule.IsMandatory.Value;
                }
                break; // First match wins
            }
        }
    }

    protected static Encoding GetEncoding(string encodingName)
    {
        return encodingName.ToUpper() switch
        {
            "UTF-8" => Encoding.UTF8,
            "UTF-16" => Encoding.Unicode,
            "ASCII" => Encoding.ASCII,
            "ISO-8859-1" => Encoding.Latin1,
            _ => Encoding.UTF8
        };
    }

    /// <summary>
    /// Parse a CSV line handling quoted values
    /// </summary>
    protected string[] ParseCsvLine(string line, char delimiter = ',')
    {
        var values = new List<string>();
        var current = "";
        var inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            var c = line[i];

            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == delimiter && !inQuotes)
            {
                values.Add(current.Trim());
                current = "";
            }
            else
            {
                current += c;
            }
        }

        values.Add(current.Trim());
        return values.ToArray();
    }

    /// <summary>
    /// Try to parse a decimal value (simple version without template)
    /// </summary>
    protected bool TryParseDecimal(string? value, out decimal result)
    {
        result = 0;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        var cleaned = value.Trim();
        cleaned = Regex.Replace(cleaned, @"[^\d\-\+\.,]", "");

        // Try invariant culture (dot as decimal separator)
        if (decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out result))
            return true;

        return false;
    }

    /// <summary>
    /// Try to parse a date with multiple common formats
    /// </summary>
    protected bool TryParseDateMultiFormat(string dateStr, out DateTime date)
    {
        date = DateTime.MinValue;

        if (string.IsNullOrWhiteSpace(dateStr))
            return false;

        string[] formats = {
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd",
            "dd.MM.yyyy HH:mm:ss",
            "dd.MM.yyyy",
            "dd/MM/yyyy HH:mm:ss",
            "dd/MM/yyyy",
            "MM/dd/yyyy",
            "dd-MM-yyyy"
        };

        foreach (var fmt in formats)
        {
            if (DateTime.TryParseExact(dateStr.Trim(), fmt, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }
        }

        return DateTime.TryParse(dateStr.Trim(), out date);
    }

    /// <summary>
    /// Build a column map from header row
    /// </summary>
    protected Dictionary<string, int> BuildColumnMap(string[] headers)
    {
        var columnMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < headers.Length; i++)
        {
            var columnName = headers[i].Trim();
            if (!string.IsNullOrEmpty(columnName) && !columnMap.ContainsKey(columnName))
            {
                columnMap[columnName] = i;
            }
        }

        return columnMap;
    }

    /// <summary>
    /// Get value from array by column name using column map
    /// </summary>
    protected string? GetValue(string[] values, Dictionary<string, int> columnMap, string columnName)
    {
        if (columnMap.TryGetValue(columnName, out var idx) && idx < values.Length)
        {
            return values[idx].Trim();
        }
        return null;
    }

    /// <summary>
    /// Group transactions by month
    /// </summary>
    public Dictionary<string, List<ParsedTransaction>> GroupByMonth(List<ParsedTransaction> transactions)
    {
        return transactions
            .GroupBy(t => t.Date.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    /// <summary>
    /// Group transactions by category
    /// </summary>
    public Dictionary<string, List<ParsedTransaction>> GroupByCategory(List<ParsedTransaction> transactions)
    {
        return transactions
            .GroupBy(t => t.Category ?? "Necategorizat")
            .OrderByDescending(g => g.Sum(t => t.Amount))
            .ToDictionary(g => g.Key, g => g.ToList());
    }
}
