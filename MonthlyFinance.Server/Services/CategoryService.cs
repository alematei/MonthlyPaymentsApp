using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public interface ICategoryService
{
    // Expense Categories
    Task<IEnumerable<ExpenseCategory>> GetExpenseCategoriesAsync();
    Task<ExpenseCategory?> GetExpenseCategoryByIdAsync(int id);
    Task<ExpenseCategory> CreateExpenseCategoryAsync(ExpenseCategory category);
    Task<ExpenseCategory?> UpdateExpenseCategoryAsync(int id, ExpenseCategory category);
    Task<bool> DeleteExpenseCategoryAsync(int id);

    // Income Categories
    Task<IEnumerable<IncomeCategory>> GetIncomeCategoriesAsync();
    Task<IncomeCategory?> GetIncomeCategoryByIdAsync(int id);
    Task<IncomeCategory> CreateIncomeCategoryAsync(IncomeCategory category);
    Task<IncomeCategory?> UpdateIncomeCategoryAsync(int id, IncomeCategory category);
    Task<bool> DeleteIncomeCategoryAsync(int id);
}

public class CategoryService(FinanceDbContext context) : ICategoryService
{
    private readonly FinanceDbContext _context = context;

    // Expense Categories
    public async Task<IEnumerable<ExpenseCategory>> GetExpenseCategoriesAsync()
    {
        return await _context.ExpenseCategories
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<ExpenseCategory?> GetExpenseCategoryByIdAsync(int id)
    {
        return await _context.ExpenseCategories.FindAsync(id);
    }

    public async Task<ExpenseCategory> CreateExpenseCategoryAsync(ExpenseCategory category)
    {
        category.CreatedAt = DateTime.Now;
        category.IsDefault = false;
        _context.ExpenseCategories.Add(category);
        await _context.SaveChangesAsync();
        return category;
    }

    public async Task<ExpenseCategory?> UpdateExpenseCategoryAsync(int id, ExpenseCategory category)
    {
        var existing = await _context.ExpenseCategories.FindAsync(id);
        if (existing == null) return null;

        existing.Name = category.Name;
        existing.Description = category.Description;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteExpenseCategoryAsync(int id)
    {
        var category = await _context.ExpenseCategories.FindAsync(id);
        if (category == null) return false;

        _context.ExpenseCategories.Remove(category);
        await _context.SaveChangesAsync();
        return true;
    }

    // Income Categories
    public async Task<IEnumerable<IncomeCategory>> GetIncomeCategoriesAsync()
    {
        return await _context.IncomeCategories
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<IncomeCategory?> GetIncomeCategoryByIdAsync(int id)
    {
        return await _context.IncomeCategories.FindAsync(id);
    }

    public async Task<IncomeCategory> CreateIncomeCategoryAsync(IncomeCategory category)
    {
        category.CreatedAt = DateTime.Now;
        category.IsDefault = false;
        _context.IncomeCategories.Add(category);
        await _context.SaveChangesAsync();
        return category;
    }

    public async Task<IncomeCategory?> UpdateIncomeCategoryAsync(int id, IncomeCategory category)
    {
        var existing = await _context.IncomeCategories.FindAsync(id);
        if (existing == null) return null;

        existing.Name = category.Name;
        existing.Description = category.Description;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteIncomeCategoryAsync(int id)
    {
        var category = await _context.IncomeCategories.FindAsync(id);
        if (category == null) return false;

        _context.IncomeCategories.Remove(category);
        await _context.SaveChangesAsync();
        return true;
    }
}
