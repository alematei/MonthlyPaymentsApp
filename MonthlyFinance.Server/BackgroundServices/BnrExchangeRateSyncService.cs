using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.BackgroundServices;

public class BnrExchangeRateSyncService(
    IServiceScopeFactory scopeFactory,
    ICachedExchangeRateService cachedRateService,
    ILogger<BnrExchangeRateSyncService> logger) : BackgroundService
{
    private readonly TimeSpan _syncInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("BNR Exchange Rate Sync Service started");

        // Run immediately on startup
        await SyncRatesAsync(stoppingToken);

        // Then run daily
        using var timer = new PeriodicTimer(_syncInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await SyncRatesAsync(stoppingToken);
        }
    }

    private async Task SyncRatesAsync(CancellationToken stoppingToken)
    {
        try
        {
            logger.LogInformation("Starting BNR exchange rate sync at {Time}", DateTime.Now);

            using var scope = scopeFactory.CreateScope();
            var bnrService = scope.ServiceProvider.GetRequiredService<IBnrExchangeRateService>();
            var dbContext = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();

            var rates = await bnrService.GetCurrentRatesAsync();
            if (rates == null)
            {
                logger.LogWarning("Failed to fetch BNR rates");
                return;
            }

            await UpdateOrCreateRateAsync(dbContext, "EUR", "RON", rates.EUR, rates.Date, stoppingToken);
            await UpdateOrCreateRateAsync(dbContext, "USD", "RON", rates.USD, rates.Date, stoppingToken);
            await UpdateOrCreateRateAsync(dbContext, "GBP", "RON", rates.GBP, rates.Date, stoppingToken);

            // Update the in-memory cache
            cachedRateService.UpdateCache(rates);

            logger.LogInformation("BNR exchange rate sync completed. EUR={EUR}, USD={USD}, GBP={GBP}",
                rates.EUR, rates.USD, rates.GBP);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during BNR exchange rate sync");
        }
    }

    private static async Task UpdateOrCreateRateAsync(
        FinanceDbContext dbContext,
        string fromCurrency,
        string toCurrency,
        decimal rate,
        DateTime date,
        CancellationToken stoppingToken)
    {
        if (rate <= 0) return;

        var existingRate = await dbContext.ExchangeRates
            .FirstOrDefaultAsync(e => e.FromCurrency == fromCurrency && e.ToCurrency == toCurrency, stoppingToken);

        if (existingRate != null)
        {
            existingRate.Rate = rate;
            existingRate.Date = date;
        }
        else
        {
            dbContext.ExchangeRates.Add(new ExchangeRate
            {
                FromCurrency = fromCurrency,
                ToCurrency = toCurrency,
                Rate = rate,
                Date = date
            });
        }

        await dbContext.SaveChangesAsync(stoppingToken);
    }
}
