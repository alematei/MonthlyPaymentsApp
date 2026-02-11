using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    private readonly ICategoryService _categoryService = categoryService;

    // Expense Categories
    [HttpGet("expense")]
    public async Task<ActionResult<IEnumerable<ExpenseCategory>>> GetExpenseCategories()
    {
        var categories = await _categoryService.GetExpenseCategoriesAsync();
        return Ok(categories);
    }

    [HttpGet("expense/{id:int}")]
    public async Task<ActionResult<ExpenseCategory>> GetExpenseCategory(int id)
    {
        var category = await _categoryService.GetExpenseCategoryByIdAsync(id);
        if (category == null) return NotFound();
        return Ok(category);
    }

    [HttpPost("expense")]
    public async Task<ActionResult<ExpenseCategory>> CreateExpenseCategory(ExpenseCategory category)
    {
        var created = await _categoryService.CreateExpenseCategoryAsync(category);
        return CreatedAtAction(nameof(GetExpenseCategory), new { id = created.Id }, created);
    }

    [HttpPut("expense/{id:int}")]
    public async Task<ActionResult<ExpenseCategory>> UpdateExpenseCategory(int id, ExpenseCategory category)
    {
        var updated = await _categoryService.UpdateExpenseCategoryAsync(id, category);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("expense/{id:int}")]
    public async Task<ActionResult> DeleteExpenseCategory(int id)
    {
        var deleted = await _categoryService.DeleteExpenseCategoryAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    // Income Categories
    [HttpGet("income")]
    public async Task<ActionResult<IEnumerable<IncomeCategory>>> GetIncomeCategories()
    {
        var categories = await _categoryService.GetIncomeCategoriesAsync();
        return Ok(categories);
    }

    [HttpGet("income/{id:int}")]
    public async Task<ActionResult<IncomeCategory>> GetIncomeCategory(int id)
    {
        var category = await _categoryService.GetIncomeCategoryByIdAsync(id);
        if (category == null) return NotFound();
        return Ok(category);
    }

    [HttpPost("income")]
    public async Task<ActionResult<IncomeCategory>> CreateIncomeCategory(IncomeCategory category)
    {
        var created = await _categoryService.CreateIncomeCategoryAsync(category);
        return CreatedAtAction(nameof(GetIncomeCategory), new { id = created.Id }, created);
    }

    [HttpPut("income/{id:int}")]
    public async Task<ActionResult<IncomeCategory>> UpdateIncomeCategory(int id, IncomeCategory category)
    {
        var updated = await _categoryService.UpdateIncomeCategoryAsync(id, category);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("income/{id:int}")]
    public async Task<ActionResult> DeleteIncomeCategory(int id)
    {
        var deleted = await _categoryService.DeleteIncomeCategoryAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }
}
