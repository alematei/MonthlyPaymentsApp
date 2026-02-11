using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class ExpenseService(FinanceDbContext context) : IExpenseService
{
    private readonly FinanceDbContext _context = context;

    public async Task<IEnumerable<Expense>> GetAllAsync()
    {
        return await _context.Expenses.OrderByDescending(e => e.Date).ToListAsync();
    }

    public async Task<IEnumerable<Expense>> GetByMonthAsync(int year, int month)
    {
        return await _context.Expenses
            .Where(e => e.Year == year && e.Month == month)
            .OrderByDescending(e => e.Date)
            .ToListAsync();
    }

    public async Task<Expense?> GetByIdAsync(int id)
    {
        return await _context.Expenses.FindAsync(id);
    }

    public async Task<Expense> CreateAsync(Expense expense)
    {
        expense.Month = expense.Date.Month;
        expense.Year = expense.Date.Year;
        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync();
        return expense;
    }

    public async Task<Expense?> UpdateAsync(int id, Expense expense)
    {
        var existing = await _context.Expenses.FindAsync(id);
        if (existing == null) return null;

        existing.Category = expense.Category;
        existing.Amount = expense.Amount;
        existing.Currency = expense.Currency;
        existing.RonAmount = expense.RonAmount;
        existing.ExchangeRate = expense.ExchangeRate;
        existing.Date = expense.Date;
        existing.Description = expense.Description;
        existing.IsRecurring = expense.IsRecurring;
        existing.IsMandatory = expense.IsMandatory;
        existing.IsPaid = expense.IsPaid;
        existing.PaymentDate = expense.PaymentDate;
        existing.Month = expense.Date.Month;
        existing.Year = expense.Date.Year;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> MarkAsPaidAsync(int id)
    {
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return false;

        expense.IsPaid = true;
        expense.PaymentDate = DateTime.Today;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var expense = await _context.Expenses.FindAsync(id);
        if (expense == null) return false;

        _context.Expenses.Remove(expense);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> GetTotalByMonthAsync(int year, int month)
    {
        return await _context.Expenses
            .Where(e => e.Year == year && e.Month == month)
            .SumAsync(e => e.Amount);
    }

    public async Task<decimal> GetMandatoryTotalByMonthAsync(int year, int month)
    {
        return await _context.Expenses
            .Where(e => e.Year == year && e.Month == month && e.IsMandatory)
            .SumAsync(e => e.Amount);
    }
}
