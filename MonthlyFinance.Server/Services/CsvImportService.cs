using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services.ImportingExternalData;

namespace MonthlyFinance.Server.Services;

/// <summary>
/// Generic CSV import service that supports any bank template
/// For bank-specific imports, use the dedicated services (BcrStatementService, BtStatementService, RevolutService)
/// </summary>
public class CsvImportService : BaseCsvParserService, ICsvImportService
{
    private readonly IExpenseService _expenseService;
    private readonly Dictionary<string, BankStatementTemplate> _templates;

    public CsvImportService(IExpenseService expenseService, ILogger<CsvImportService> logger) : base(logger)
    {
        _expenseService = expenseService;
        _templates = InitializeGenericTemplates();
    }

    private static Dictionary<string, BankStatementTemplate> InitializeGenericTemplates()
    {
        return new Dictionary<string, BankStatementTemplate>
        {
            ["generic"] = new BankStatementTemplate
            {
                Id = "generic",
                BankName = "Generic CSV",
                Description = "Generic CSV format with Date, Description, Amount columns",
                Delimiter = ",",
                HasHeaderRow = true,
                DateColumn = new ColumnMapping { Index = 0 },
                DescriptionColumn = new ColumnMapping { Index = 1 },
                AmountColumn = new ColumnMapping { Index = 2 },
                DateFormat = "yyyy-MM-dd",
                NegativeAmountsAreExpenses = true
            },
            ["generic-semicolon"] = new BankStatementTemplate
            {
                Id = "generic-semicolon",
                BankName = "Generic CSV (Semicolon)",
                Description = "Generic CSV with semicolon delimiter",
                Delimiter = ";",
                HasHeaderRow = true,
                DateColumn = new ColumnMapping { Index = 0 },
                DescriptionColumn = new ColumnMapping { Index = 1 },
                AmountColumn = new ColumnMapping { Index = 2 },
                DateFormat = "dd.MM.yyyy",
                DecimalSeparator = ",",
                ThousandsSeparator = ".",
                NegativeAmountsAreExpenses = true
            }
        };
    }

    public IEnumerable<BankStatementTemplate> GetTemplates() => _templates.Values;

    public BankStatementTemplate? GetTemplate(string templateId) =>
        _templates.TryGetValue(templateId, out var template) ? template : null;

    public new CsvImportResult ParseCsv(string csvContent, BankStatementTemplate template)
    {
        return base.ParseCsv(csvContent, template);
    }

    public async Task<CsvImportResult> ImportTransactionsAsync(List<ParsedTransaction> transactions, string defaultCurrency = "RON")
    {
        var result = new CsvImportResult
        {
            TotalRows = transactions.Count
        };

        foreach (var transaction in transactions.Where(t => t.IsExpense && t.Error == null))
        {
            try
            {
                var expense = new Expense
                {
                    Category = transaction.Category ?? "Import",
                    Amount = transaction.Amount,
                    Currency = transaction.Currency ?? defaultCurrency,
                    Date = transaction.Date,
                    Description = transaction.Description,
                    IsMandatory = transaction.IsMandatory ?? false,
                    IsRecurring = false
                };

                await _expenseService.CreateAsync(expense);
                result.ImportedCount++;
            }
            catch (Exception ex)
            {
                result.ErrorCount++;
                result.Errors.Add($"Failed to import '{transaction.Description}': {ex.Message}");
            }
        }

        result.Success = result.ImportedCount > 0;
        result.SkippedCount = transactions.Count - result.ImportedCount - result.ErrorCount;

        return result;
    }
}
