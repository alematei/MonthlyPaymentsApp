using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExpensesController(IExpenseService expenseService) : ControllerBase
{
    private readonly IExpenseService _expenseService = expenseService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Expense>>> GetAll()
    {
        var expenses = await _expenseService.GetAllAsync();
        return Ok(expenses);
    }

    [HttpGet("{year:int}/{month:int}")]
    public async Task<ActionResult<IEnumerable<Expense>>> GetByMonth(int year, int month)
    {
        var expenses = await _expenseService.GetByMonthAsync(year, month);
        return Ok(expenses);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Expense>> GetById(int id)
    {
        var expense = await _expenseService.GetByIdAsync(id);
        if (expense == null) return NotFound();
        return Ok(expense);
    }

    [HttpPost]
    public async Task<ActionResult<Expense>> Create(Expense expense)
    {
        var created = await _expenseService.CreateAsync(expense);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Expense>> Update(int id, Expense expense)
    {
        var updated = await _expenseService.UpdateAsync(id, expense);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _expenseService.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpGet("{year:int}/{month:int}/total")]
    public async Task<ActionResult<decimal>> GetTotal(int year, int month)
    {
        var total = await _expenseService.GetTotalByMonthAsync(year, month);
        return Ok(total);
    }

    [HttpGet("{year:int}/{month:int}/mandatory")]
    public async Task<ActionResult<decimal>> GetMandatoryTotal(int year, int month)
    {
        var total = await _expenseService.GetMandatoryTotalByMonthAsync(year, month);
        return Ok(total);
    }

    [HttpPut("{id:int}/pay")]
    public async Task<ActionResult> MarkAsPaid(int id)
    {
        var success = await _expenseService.MarkAsPaidAsync(id);
        if (!success) return NotFound();
        return NoContent();
    }
}
