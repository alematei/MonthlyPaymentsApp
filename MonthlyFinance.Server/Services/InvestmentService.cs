using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class InvestmentService(FinanceDbContext context) : IInvestmentService
{
    private readonly FinanceDbContext _context = context;

    public async Task<IEnumerable<Investment>> GetAllAsync()
    {
        return await _context.Investments.OrderBy(i => i.OnPlatform).ThenBy(i => i.Name).ToListAsync();
    }

    public async Task<Investment?> GetByIdAsync(int id)
    {
        return await _context.Investments.FindAsync(id);
    }

    public async Task<Investment> CreateAsync(Investment investment)
    {
        _context.Investments.Add(investment);
        await _context.SaveChangesAsync();
        return investment;
    }

    public async Task<Investment?> UpdateAsync(int id, Investment investment)
    {
        var existing = await _context.Investments.FindAsync(id);
        if (existing == null) return null;

        existing.Type = investment.Type;
        existing.Name = investment.Name;
        existing.Amount = investment.Amount;
        existing.Currency = investment.Currency;
        existing.CurrentValue = investment.CurrentValue;
        existing.Description = investment.Description;
        existing.OnPlatform = investment.OnPlatform;
        existing.RonAmount = investment.RonAmount;
        existing.RonCurrentValue = investment.RonCurrentValue;
        existing.ProfitAmount = investment.ProfitAmount;
        existing.RonProfitAmount = investment.RonProfitAmount;
        existing.ProfitPercentage = investment.ProfitPercentage;
        existing.LastSyncDate = investment.LastSyncDate;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var investment = await _context.Investments.FindAsync(id);
        if (investment == null) return false;

        _context.Investments.Remove(investment);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> GetTotalPortfolioValueAsync()
    {
        return await _context.Investments
            .SumAsync(i => i.CurrentValue ?? i.Amount);
    }

    public async Task<decimal> GetTotalRonPortfolioValueAsync()
    {
        return await _context.Investments
            .SumAsync(i => i.RonCurrentValue ?? i.RonAmount ?? i.Amount);
    }
}
