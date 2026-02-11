using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface IBcrStatementService
{
    Task<CsvImportResult> ImportFromCsvAsync(Stream fileStream, CancellationToken cancellationToken = default);
    BankStatementTemplate GetTemplate();
    Dictionary<string, List<ParsedTransaction>> GroupByMonth(List<ParsedTransaction> transactions);
    Dictionary<string, List<ParsedTransaction>> GroupByCategory(List<ParsedTransaction> transactions);
}

public class BcrStatementService : BaseCsvParserService, IBcrStatementService
{
    private readonly BankStatementTemplate _template;
    private readonly ICategoryRuleService _categoryRuleService;

    public BcrStatementService(ILogger<BcrStatementService> logger, ICategoryRuleService categoryRuleService) : base(logger)
    {
        _categoryRuleService = categoryRuleService;
        _template = CreateTemplate();
    }

    private static BankStatementTemplate CreateTemplate()
    {
        return new BankStatementTemplate
        {
            Id = "bcr",
            BankName = "BCR (Banca Comerciala Romana)",
            Description = "Extras de cont BCR / George Banking",
            Delimiter = ",",
            HasHeaderRow = true,
            DateColumn = new ColumnMapping { Index = 10 }, // Transaction completion date
            DescriptionColumn = new ColumnMapping { Index = 12 }, // Transaction's details
            DebitColumn = new ColumnMapping { Index = 14 }, // Debit (amount) - expenses
            CreditColumn = new ColumnMapping { Index = 15 }, // Credit (amount) - income
            CurrencyColumn = new ColumnMapping { Index = 4 }, // Currency
            DateFormat = "dd.MM.yyyy",
            DecimalSeparator = ".",
            ThousandsSeparator = ",",
            DefaultCurrency = "RON",
            Filter = new TransactionFilter
            {
                ExpensesOnly = false // Import both expenses and income
            },
            // Category rules are now stored in database (CategoryRules table)
            CategoryRules = new List<CategoryRule>()
        };
    }

    public BankStatementTemplate GetTemplate() => _template;

    public async Task<CsvImportResult> ImportFromCsvAsync(Stream fileStream, CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await ParseCsvAsync(fileStream, _template);

            // Apply database category rules
            await _categoryRuleService.ApplyRulesAsync(result.Transactions, BankSources.BCR);

            _logger.LogInformation("Successfully parsed {Count} transactions from BCR statement",
                result.Transactions.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import BCR statement");
            return new CsvImportResult
            {
                Success = false,
                Errors = { $"Failed to import: {ex.Message}" }
            };
        }
    }
}
