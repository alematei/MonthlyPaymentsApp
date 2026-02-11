using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.BackgroundServices;

public class RecurringTransactionSyncService(
    IServiceScopeFactory scopeFactory,
    ICachedExchangeRateService cachedRateService,
    ILogger<RecurringTransactionSyncService> logger) : BackgroundService
{
    private readonly TimeSpan _syncInterval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Recurring Transaction Sync Service started");

        // Run immediately on startup
        await SyncRecurringTransactionsAsync(stoppingToken);

        // Then run daily
        using var timer = new PeriodicTimer(_syncInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await SyncRecurringTransactionsAsync(stoppingToken);
        }
    }

    private async Task SyncRecurringTransactionsAsync(CancellationToken stoppingToken)
    {
        try
        {
            var today = DateTime.Today;
            logger.LogInformation("Starting recurring transaction sync for day {Day} at {Time}", today.Day, DateTime.Now);

            using var scope = scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();

            // Get cached exchange rates
            var rates = cachedRateService.GetCachedRates();
            if (rates == null)
            {
                logger.LogWarning("No cached BNR rates available for recurring transaction sync");
                return;
            }

            // Update recurring incomes with foreign currency for today
            var incomesUpdated = await UpdateRecurringIncomesAsync(dbContext, today, rates, stoppingToken);

            // Update recurring expenses with foreign currency for today
            var expensesUpdated = await UpdateRecurringExpensesAsync(dbContext, today, rates, stoppingToken);

            logger.LogInformation("Recurring transaction sync completed. Incomes updated: {Incomes}, Expenses updated: {Expenses}",
                incomesUpdated, expensesUpdated);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during recurring transaction sync");
        }
    }

    private async Task<int> UpdateRecurringIncomesAsync(
        FinanceDbContext dbContext,
        DateTime today,
        BnrExchangeRates rates,
        CancellationToken stoppingToken)
    {
        // Find recurring incomes with foreign currency where the day matches today
        var recurringIncomes = await dbContext.Incomes
            .Where(i => i.IsRecurring && i.Currency != "RON" && i.Date.Day == today.Day)
            .ToListAsync(stoppingToken);

        var updatedCount = 0;
        foreach (var income in recurringIncomes)
        {
            var rate = GetRate(income.Currency, rates);
            if (rate > 0)
            {
                income.ExchangeRate = rate;
                income.RonAmount = income.Amount * rate;
                updatedCount++;

                logger.LogDebug("Updated income {Id}: {Amount} {Currency} = {RonAmount} RON (rate: {Rate})",
                    income.Id, income.Amount, income.Currency, income.RonAmount, rate);
            }
        }

        if (updatedCount > 0)
        {
            await dbContext.SaveChangesAsync(stoppingToken);
        }

        return updatedCount;
    }

    private async Task<int> UpdateRecurringExpensesAsync(
        FinanceDbContext dbContext,
        DateTime today,
        BnrExchangeRates rates,
        CancellationToken stoppingToken)
    {
        // Find recurring expenses with foreign currency where the day matches today
        var recurringExpenses = await dbContext.Expenses
            .Where(e => e.IsRecurring && e.Currency != "RON" && e.Date.Day == today.Day)
            .ToListAsync(stoppingToken);

        var updatedCount = 0;
        foreach (var expense in recurringExpenses)
        {
            var rate = GetRate(expense.Currency, rates);
            if (rate > 0)
            {
                expense.ExchangeRate = rate;
                expense.RonAmount = expense.Amount * rate;
                updatedCount++;

                logger.LogDebug("Updated expense {Id}: {Amount} {Currency} = {RonAmount} RON (rate: {Rate})",
                    expense.Id, expense.Amount, expense.Currency, expense.RonAmount, rate);
            }
        }

        if (updatedCount > 0)
        {
            await dbContext.SaveChangesAsync(stoppingToken);
        }

        return updatedCount;
    }

    private static decimal GetRate(string currency, BnrExchangeRates rates)
    {
        return currency switch
        {
            "EUR" => rates.EUR,
            "USD" => rates.USD,
            "GBP" => rates.GBP,
            _ => 0
        };
    }
}
