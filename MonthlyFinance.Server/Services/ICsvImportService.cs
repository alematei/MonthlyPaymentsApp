using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface ICsvImportService
{
    /// <summary>
    /// Get all available bank statement templates
    /// </summary>
    IEnumerable<BankStatementTemplate> GetTemplates();

    /// <summary>
    /// Get a specific template by ID
    /// </summary>
    BankStatementTemplate? GetTemplate(string templateId);

    /// <summary>
    /// Parse a CSV file using the specified template
    /// </summary>
    CsvImportResult ParseCsv(string csvContent, BankStatementTemplate template);

    /// <summary>
    /// Import parsed transactions as expenses
    /// </summary>
    Task<CsvImportResult> ImportTransactionsAsync(List<ParsedTransaction> transactions, string defaultCurrency = "RON");
}
