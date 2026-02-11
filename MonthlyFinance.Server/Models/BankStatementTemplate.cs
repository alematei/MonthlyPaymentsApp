namespace MonthlyFinance.Server.Models;

/// <summary>
/// Defines how to parse a bank's CSV statement format
/// </summary>
public class BankStatementTemplate
{
    public string Id { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    // CSV format settings
    public string Delimiter { get; set; } = ",";
    public string Encoding { get; set; } = "UTF-8";
    public int SkipRows { get; set; } = 0; // Header rows to skip
    public bool HasHeaderRow { get; set; } = true;

    // Column mappings (0-based index or column name)
    public ColumnMapping DateColumn { get; set; } = new();
    public ColumnMapping DescriptionColumn { get; set; } = new();
    public ColumnMapping AmountColumn { get; set; } = new();
    public ColumnMapping? DebitColumn { get; set; } // Some banks have separate debit/credit columns
    public ColumnMapping? CreditColumn { get; set; }
    public ColumnMapping? CurrencyColumn { get; set; }

    // Amount parsing
    public string DateFormat { get; set; } = "yyyy-MM-dd";
    public string DecimalSeparator { get; set; } = ".";
    public string ThousandsSeparator { get; set; } = ",";
    public string DefaultCurrency { get; set; } = "RON";
    public bool NegativeAmountsAreExpenses { get; set; } = true; // If true, negative = expense; if false, positive = expense

    // Filtering
    public TransactionFilter? Filter { get; set; }

    // Category mapping rules
    public List<CategoryRule> CategoryRules { get; set; } = new();
}

public class ColumnMapping
{
    public int? Index { get; set; } // 0-based column index
    public string? Name { get; set; } // Column header name (if HasHeaderRow = true)

    public bool IsConfigured => Index.HasValue || !string.IsNullOrEmpty(Name);
}

public class TransactionFilter
{
    public bool ExpensesOnly { get; set; } = true; // Only import expenses, not income
    public List<string> ExcludeDescriptions { get; set; } = new(); // Descriptions to exclude (contains match)
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
}

public class CategoryRule
{
    public string Pattern { get; set; } = string.Empty; // Text pattern to match in description
    public bool IsRegex { get; set; } = false;
    public string Category { get; set; } = string.Empty; // Category to assign
    public bool? IsMandatory { get; set; } // Override mandatory flag
}

/// <summary>
/// Represents a parsed row from a bank statement
/// </summary>
public class ParsedTransaction
{
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "RON";
    public string? Category { get; set; }
    public bool? IsMandatory { get; set; }
    public bool IsExpense { get; set; }
    public int RowNumber { get; set; }
    public string? Error { get; set; }
}

/// <summary>
/// Result of a CSV import operation
/// </summary>
public class CsvImportResult
{
    public bool Success { get; set; }
    public int TotalRows { get; set; }
    public int ImportedCount { get; set; }
    public int SkippedCount { get; set; }
    public int ErrorCount { get; set; }
    public List<ParsedTransaction> Transactions { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Request to import CSV with preview option
/// </summary>
public class CsvImportRequest
{
    public string TemplateId { get; set; } = string.Empty;
    public string CsvContent { get; set; } = string.Empty;
    public bool PreviewOnly { get; set; } = true; // If true, only parse and return preview
}
