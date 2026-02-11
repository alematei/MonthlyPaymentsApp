using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface IExpenseService
{
    Task<IEnumerable<Expense>> GetAllAsync();
    Task<IEnumerable<Expense>> GetByMonthAsync(int year, int month);
    Task<Expense?> GetByIdAsync(int id);
    Task<Expense> CreateAsync(Expense expense);
    Task<Expense?> UpdateAsync(int id, Expense expense);
    Task<bool> DeleteAsync(int id);
    Task<bool> MarkAsPaidAsync(int id);
    Task<decimal> GetTotalByMonthAsync(int year, int month);
    Task<decimal> GetMandatoryTotalByMonthAsync(int year, int month);
}
