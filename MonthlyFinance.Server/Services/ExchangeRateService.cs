using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class ExchangeRateService(FinanceDbContext context) : IExchangeRateService
{
    private readonly FinanceDbContext _context = context;

    public async Task<IEnumerable<ExchangeRate>> GetAllAsync()
    {
        return await _context.ExchangeRates.OrderBy(e => e.FromCurrency).ToListAsync();
    }

    public async Task<ExchangeRate?> GetByIdAsync(int id)
    {
        return await _context.ExchangeRates.FindAsync(id);
    }

    public async Task<ExchangeRate?> GetRateAsync(string fromCurrency, string toCurrency)
    {
        return await _context.ExchangeRates
            .Where(e => e.FromCurrency == fromCurrency && e.ToCurrency == toCurrency)
            .OrderByDescending(e => e.Date)
            .FirstOrDefaultAsync();
    }

    public async Task<ExchangeRate> CreateAsync(ExchangeRate rate)
    {
        _context.ExchangeRates.Add(rate);
        await _context.SaveChangesAsync();
        return rate;
    }

    public async Task<ExchangeRate?> UpdateAsync(int id, ExchangeRate rate)
    {
        var existing = await _context.ExchangeRates.FindAsync(id);
        if (existing == null) return null;

        existing.FromCurrency = rate.FromCurrency;
        existing.ToCurrency = rate.ToCurrency;
        existing.Rate = rate.Rate;
        existing.Date = rate.Date;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var rate = await _context.ExchangeRates.FindAsync(id);
        if (rate == null) return false;

        _context.ExchangeRates.Remove(rate);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency)
    {
        if (fromCurrency == toCurrency) return amount;

        var rate = await GetRateAsync(fromCurrency, toCurrency);
        if (rate != null)
        {
            return amount * rate.Rate;
        }

        var reverseRate = await GetRateAsync(toCurrency, fromCurrency);
        if (reverseRate != null)
        {
            return amount / reverseRate.Rate;
        }

        return amount;
    }
}
