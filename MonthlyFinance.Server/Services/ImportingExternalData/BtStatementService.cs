using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface IBtStatementService
{
    Task<CsvImportResult> ImportFromCsvAsync(Stream fileStream, CancellationToken cancellationToken = default);
    BankStatementTemplate GetTemplate();
    Dictionary<string, List<ParsedTransaction>> GroupByMonth(List<ParsedTransaction> transactions);
    Dictionary<string, List<ParsedTransaction>> GroupByCategory(List<ParsedTransaction> transactions);
}

public class BtStatementService : BaseCsvParserService, IBtStatementService
{
    private readonly BankStatementTemplate _template;
    private readonly ICategoryRuleService _categoryRuleService;

    public BtStatementService(ILogger<BtStatementService> logger, ICategoryRuleService categoryRuleService) : base(logger)
    {
        _categoryRuleService = categoryRuleService;
        _template = CreateTemplate();
    }

    private static BankStatementTemplate CreateTemplate()
    {
        return new BankStatementTemplate
        {
            Id = "bt",
            BankName = "BT (Banca Transilvania)",
            Description = "Extras de cont BT / BT24",
            Delimiter = ",",
            HasHeaderRow = true,
            SkipRows = 18, // Skip metadata rows before header
            DateColumn = new ColumnMapping { Index = 0 }, // Data tranzactie
            DescriptionColumn = new ColumnMapping { Index = 4 }, // Descriere
            DebitColumn = new ColumnMapping { Index = 5 }, // Debit (expenses)
            CreditColumn = new ColumnMapping { Index = 6 }, // Credit (income)
            DateFormat = "dd/MM/yyyy",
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
            await _categoryRuleService.ApplyRulesAsync(result.Transactions, BankSources.BT);

            _logger.LogInformation("Successfully parsed {Count} transactions from BT statement",
                result.Transactions.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import BT statement");
            return new CsvImportResult
            {
                Success = false,
                Errors = { $"Failed to import: {ex.Message}" }
            };
        }
    }
}
