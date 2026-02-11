using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface ICalculationService
{
    Task<MonthlyBalance> GetMonthlyBalanceAsync(int year, int month);
    Task<IEnumerable<MonthlyBalance>> GetYearlyBalancesAsync(int year);
    Task<decimal> CalculateAverageMonthlyExpenseAsync(int year);
    Task<decimal> CalculateAverageMonthlyIncomeAsync(int year);
    Task<decimal> CalculateTotalSavingsAsync(int year);
    Task<Dictionary<string, decimal>> GetExpensesByCategoryAsync(int year, int month);
    Task<Dictionary<string, decimal>> GetIncomeBySourceAsync(int year, int month);
}
