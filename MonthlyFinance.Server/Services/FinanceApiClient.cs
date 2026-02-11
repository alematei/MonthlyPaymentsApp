using System.Net.Http.Json;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class FinanceApiClient(HttpClient http)
{
    private readonly HttpClient _http = http;

    // Incomes
    public async Task<List<Income>> GetIncomesAsync(int year, int month)
        => await _http.GetFromJsonAsync<List<Income>>($"api/incomes/{year}/{month}") ?? [];

    public async Task<Income?> CreateIncomeAsync(Income income)
    {
        var response = await _http.PostAsJsonAsync("api/incomes", income);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Income>() : null;
    }

    public async Task DeleteIncomeAsync(int id)
        => await _http.DeleteAsync($"api/incomes/{id}");

    public async Task<Income?> UpdateIncomeAsync(int id, Income income)
    {
        var response = await _http.PutAsJsonAsync($"api/incomes/{id}", income);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Income>() : null;
    }

    public async Task<bool> MarkIncomeAsReceivedAsync(int id)
    {
        var response = await _http.PutAsync($"api/incomes/{id}/receive", null);
        return response.IsSuccessStatusCode;
    }

    // Expenses
    public async Task<List<Expense>> GetExpensesAsync(int year, int month)
        => await _http.GetFromJsonAsync<List<Expense>>($"api/expenses/{year}/{month}") ?? [];

    public async Task<Expense?> CreateExpenseAsync(Expense expense)
    {
        var response = await _http.PostAsJsonAsync("api/expenses", expense);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Expense>() : null;
    }

    public async Task DeleteExpenseAsync(int id)
        => await _http.DeleteAsync($"api/expenses/{id}");

    public async Task<Expense?> UpdateExpenseAsync(int id, Expense expense)
    {
        var response = await _http.PutAsJsonAsync($"api/expenses/{id}", expense);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Expense>() : null;
    }

    public async Task<bool> MarkExpenseAsPaidAsync(int id)
    {
        var response = await _http.PutAsync($"api/expenses/{id}/pay", null);
        return response.IsSuccessStatusCode;
    }

    // Investments
    public async Task<List<Investment>> GetInvestmentsAsync()
        => await _http.GetFromJsonAsync<List<Investment>>("api/investments") ?? [];

    public async Task<Investment?> CreateInvestmentAsync(Investment investment)
    {
        var response = await _http.PostAsJsonAsync("api/investments", investment);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Investment>() : null;
    }

    public async Task<Investment?> UpdateInvestmentAsync(int id, Investment investment)
    {
        var response = await _http.PutAsJsonAsync($"api/investments/{id}", investment);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Investment>() : null;
    }

    public async Task DeleteInvestmentAsync(int id)
        => await _http.DeleteAsync($"api/investments/{id}");

    public async Task<decimal> GetPortfolioValueAsync()
        => await _http.GetFromJsonAsync<decimal>("api/investments/portfolio");

    public async Task<decimal> GetRonPortfolioValueAsync()
        => await _http.GetFromJsonAsync<decimal>("api/investments/portfolio/ron");

    // Exchange Rates
    public async Task<List<ExchangeRate>> GetExchangeRatesAsync()
        => await _http.GetFromJsonAsync<List<ExchangeRate>>("api/exchangerates") ?? [];

    public async Task<BnrExchangeRates?> GetBnrExchangeRatesAsync()
        => await _http.GetFromJsonAsync<BnrExchangeRates>("api/exchangerates/bnr");

    // Balance & Calculations
    public async Task<MonthlyBalance?> GetMonthlyBalanceAsync(int year, int month)
        => await _http.GetFromJsonAsync<MonthlyBalance>($"api/balance/{year}/{month}");

    public async Task<Dictionary<string, decimal>> GetExpensesByCategoryAsync(int year, int month)
        => await _http.GetFromJsonAsync<Dictionary<string, decimal>>($"api/balance/{year}/{month}/expenses-by-category") ?? [];

    public async Task<Dictionary<string, decimal>> GetIncomeBySourceAsync(int year, int month)
        => await _http.GetFromJsonAsync<Dictionary<string, decimal>>($"api/balance/{year}/{month}/income-by-source") ?? [];

    // CSV Import
    public async Task<List<BankStatementTemplate>> GetImportTemplatesAsync()
        => await _http.GetFromJsonAsync<List<BankStatementTemplate>>("api/import/templates") ?? [];

    public async Task<CsvImportResult?> PreviewCsvAsync(string templateId, string csvContent)
    {
        var request = new CsvImportRequest { TemplateId = templateId, CsvContent = csvContent, PreviewOnly = true };
        var response = await _http.PostAsJsonAsync("api/import/preview", request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CsvImportResult>() : null;
    }

    public async Task<CsvImportResult?> ImportCsvAsync(string templateId, string csvContent)
    {
        var request = new CsvImportRequest { TemplateId = templateId, CsvContent = csvContent, PreviewOnly = false };
        var response = await _http.PostAsJsonAsync("api/import/expenses", request);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CsvImportResult>() : null;
    }

    // Expense Categories
    public async Task<List<ExpenseCategory>> GetExpenseCategoriesAsync()
        => await _http.GetFromJsonAsync<List<ExpenseCategory>>("api/categories/expense") ?? [];

    public async Task<ExpenseCategory?> CreateExpenseCategoryAsync(ExpenseCategory category)
    {
        var response = await _http.PostAsJsonAsync("api/categories/expense", category);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ExpenseCategory>() : null;
    }

    public async Task<ExpenseCategory?> UpdateExpenseCategoryAsync(int id, ExpenseCategory category)
    {
        var response = await _http.PutAsJsonAsync($"api/categories/expense/{id}", category);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<ExpenseCategory>() : null;
    }

    public async Task DeleteExpenseCategoryAsync(int id)
        => await _http.DeleteAsync($"api/categories/expense/{id}");

    // Income Categories
    public async Task<List<IncomeCategory>> GetIncomeCategoriesAsync()
        => await _http.GetFromJsonAsync<List<IncomeCategory>>("api/categories/income") ?? [];

    public async Task<IncomeCategory?> CreateIncomeCategoryAsync(IncomeCategory category)
    {
        var response = await _http.PostAsJsonAsync("api/categories/income", category);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<IncomeCategory>() : null;
    }

    public async Task<IncomeCategory?> UpdateIncomeCategoryAsync(int id, IncomeCategory category)
    {
        var response = await _http.PutAsJsonAsync($"api/categories/income/{id}", category);
        return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<IncomeCategory>() : null;
    }

    public async Task DeleteIncomeCategoryAsync(int id)
        => await _http.DeleteAsync($"api/categories/income/{id}");
}
