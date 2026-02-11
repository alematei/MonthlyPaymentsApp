using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface IBnrExchangeRateService
{
    Task<BnrExchangeRates?> GetCurrentRatesAsync();
}
