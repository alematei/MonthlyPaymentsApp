using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class CalculationService(FinanceDbContext context) : ICalculationService
{
    private readonly FinanceDbContext _context = context;

    public async Task<MonthlyBalance> GetMonthlyBalanceAsync(int year, int month)
    {
        var incomes = await _context.Incomes
            .Where(i => i.Year == year && i.Month == month)
            .ToListAsync();

        var expenses = await _context.Expenses
            .Where(e => e.Year == year && e.Month == month)
            .ToListAsync();

        var totalInvestmentsValue = await _context.Investments
            .SumAsync(i => i.RonCurrentValue ?? i.RonAmount ?? i.Amount);

        return new MonthlyBalance
        {
            Year = year,
            Month = month,
            TotalIncome = incomes.Sum(i => i.Amount),
            TotalExpenses = expenses.Sum(e => e.Amount),
            TotalMandatoryExpenses = expenses.Where(e => e.IsMandatory).Sum(e => e.Amount),
            TotalOptionalExpenses = expenses.Where(e => !e.IsMandatory).Sum(e => e.Amount),
            TotalInvestments = totalInvestmentsValue
        };
    }

    public async Task<IEnumerable<MonthlyBalance>> GetYearlyBalancesAsync(int year)
    {
        var balances = new List<MonthlyBalance>();

        for (int month = 1; month <= 12; month++)
        {
            var balance = await GetMonthlyBalanceAsync(year, month);
            balances.Add(balance);
        }

        return balances;
    }

    public async Task<decimal> CalculateAverageMonthlyExpenseAsync(int year)
    {
        var expenses = await _context.Expenses
            .Where(e => e.Year == year)
            .ToListAsync();

        if (!expenses.Any()) return 0;

        var monthsWithData = expenses.Select(e => e.Month).Distinct().Count();
        return expenses.Sum(e => e.Amount) / monthsWithData;
    }

    public async Task<decimal> CalculateAverageMonthlyIncomeAsync(int year)
    {
        var incomes = await _context.Incomes
            .Where(i => i.Year == year)
            .ToListAsync();

        if (!incomes.Any()) return 0;

        var monthsWithData = incomes.Select(i => i.Month).Distinct().Count();
        return incomes.Sum(i => i.Amount) / monthsWithData;
    }

    public async Task<decimal> CalculateTotalSavingsAsync(int year)
    {
        var balances = await GetYearlyBalancesAsync(year);
        return balances.Sum(b => b.NetBalance);
    }

    public async Task<Dictionary<string, decimal>> GetExpensesByCategoryAsync(int year, int month)
    {
        var expenses = await _context.Expenses
            .Where(e => e.Year == year && e.Month == month)
            .GroupBy(e => e.Category)
            .Select(g => new { Category = g.Key, Total = g.Sum(e => e.Amount) })
            .ToListAsync();

        return expenses.ToDictionary(e => e.Category, e => e.Total);
    }

    public async Task<Dictionary<string, decimal>> GetIncomeBySourceAsync(int year, int month)
    {
        var incomes = await _context.Incomes
            .Where(i => i.Year == year && i.Month == month)
            .GroupBy(i => i.Source)
            .Select(g => new { Source = g.Key, Total = g.Sum(i => i.Amount) })
            .ToListAsync();

        return incomes.ToDictionary(i => i.Source, i => i.Total);
    }
}
