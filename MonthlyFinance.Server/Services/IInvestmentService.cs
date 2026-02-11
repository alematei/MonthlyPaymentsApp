using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface IInvestmentService
{
    Task<IEnumerable<Investment>> GetAllAsync();
    Task<Investment?> GetByIdAsync(int id);
    Task<Investment> CreateAsync(Investment investment);
    Task<Investment?> UpdateAsync(int id, Investment investment);
    Task<bool> DeleteAsync(int id);
    Task<decimal> GetTotalPortfolioValueAsync();
    Task<decimal> GetTotalRonPortfolioValueAsync();
}
