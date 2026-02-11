using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface IIncomeService
{
    Task<IEnumerable<Income>> GetAllAsync();
    Task<IEnumerable<Income>> GetByMonthAsync(int year, int month);
    Task<Income?> GetByIdAsync(int id);
    Task<Income> CreateAsync(Income income);
    Task<Income?> UpdateAsync(int id, Income income);
    Task<bool> DeleteAsync(int id);
    Task<bool> MarkAsReceivedAsync(int id);
    Task<decimal> GetTotalByMonthAsync(int year, int month);
}
