using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class IncomeService(FinanceDbContext context) : IIncomeService
{
    private readonly FinanceDbContext _context = context;

    public async Task<IEnumerable<Income>> GetAllAsync()
    {
        return await _context.Incomes.OrderByDescending(i => i.Date).ToListAsync();
    }

    public async Task<IEnumerable<Income>> GetByMonthAsync(int year, int month)
    {
        return await _context.Incomes
            .Where(i => i.Year == year && i.Month == month)
            .OrderByDescending(i => i.Date)
            .ToListAsync();
    }

    public async Task<Income?> GetByIdAsync(int id)
    {
        return await _context.Incomes.FindAsync(id);
    }

    public async Task<Income> CreateAsync(Income income)
    {
        income.Month = income.Date.Month;
        income.Year = income.Date.Year;
        _context.Incomes.Add(income);
        await _context.SaveChangesAsync();
        return income;
    }

    public async Task<Income?> UpdateAsync(int id, Income income)
    {
        var existing = await _context.Incomes.FindAsync(id);
        if (existing == null) return null;

        existing.Source = income.Source;
        existing.Amount = income.Amount;
        existing.Currency = income.Currency;
        existing.RonAmount = income.RonAmount;
        existing.ExchangeRate = income.ExchangeRate;
        existing.Date = income.Date;
        existing.Description = income.Description;
        existing.IsRecurring = income.IsRecurring;
        existing.IsReceived = income.IsReceived;
        existing.PaymentDate = income.PaymentDate;
        existing.Month = income.Date.Month;
        existing.Year = income.Date.Year;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> MarkAsReceivedAsync(int id)
    {
        var income = await _context.Incomes.FindAsync(id);
        if (income == null) return false;

        income.IsReceived = true;
        income.PaymentDate = DateTime.Today;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var income = await _context.Incomes.FindAsync(id);
        if (income == null) return false;

        _context.Incomes.Remove(income);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> GetTotalByMonthAsync(int year, int month)
    {
        return await _context.Incomes
            .Where(i => i.Year == year && i.Month == month)
            .SumAsync(i => i.Amount);
    }
}
