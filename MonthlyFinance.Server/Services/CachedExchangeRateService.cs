using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface ICachedExchangeRateService
{
    BnrExchangeRates? GetCachedRates();
    void UpdateCache(BnrExchangeRates rates);
    decimal GetRate(string currency);
}

public class CachedExchangeRateService : ICachedExchangeRateService
{
    private BnrExchangeRates? _cachedRates;
    private readonly Lock _lock = new();

    public BnrExchangeRates? GetCachedRates()
    {
        lock (_lock)
        {
            return _cachedRates;
        }
    }

    public void UpdateCache(BnrExchangeRates rates)
    {
        lock (_lock)
        {
            _cachedRates = rates;
        }
    }

    public decimal GetRate(string currency)
    {
        lock (_lock)
        {
            if (_cachedRates == null) return 1;

            return currency switch
            {
                "EUR" => _cachedRates.EUR,
                "USD" => _cachedRates.USD,
                "GBP" => _cachedRates.GBP,
                _ => 1
            };
        }
    }
}
