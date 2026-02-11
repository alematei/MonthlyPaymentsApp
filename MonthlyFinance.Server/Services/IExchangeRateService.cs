using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface IExchangeRateService
{
    Task<IEnumerable<ExchangeRate>> GetAllAsync();
    Task<ExchangeRate?> GetByIdAsync(int id);
    Task<ExchangeRate?> GetRateAsync(string fromCurrency, string toCurrency);
    Task<ExchangeRate> CreateAsync(ExchangeRate rate);
    Task<ExchangeRate?> UpdateAsync(int id, ExchangeRate rate);
    Task<bool> DeleteAsync(int id);
    Task<decimal> ConvertAsync(decimal amount, string fromCurrency, string toCurrency);
}
