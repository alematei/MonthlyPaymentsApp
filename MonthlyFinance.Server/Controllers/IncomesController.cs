using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IncomesController(IIncomeService incomeService) : ControllerBase
{
    private readonly IIncomeService _incomeService = incomeService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Income>>> GetAll()
    {
        var incomes = await _incomeService.GetAllAsync();
        return Ok(incomes);
    }

    [HttpGet("{year:int}/{month:int}")]
    public async Task<ActionResult<IEnumerable<Income>>> GetByMonth(int year, int month)
    {
        var incomes = await _incomeService.GetByMonthAsync(year, month);
        return Ok(incomes);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Income>> GetById(int id)
    {
        var income = await _incomeService.GetByIdAsync(id);
        if (income == null) return NotFound();
        return Ok(income);
    }

    [HttpPost]
    public async Task<ActionResult<Income>> Create(Income income)
    {
        var created = await _incomeService.CreateAsync(income);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Income>> Update(int id, Income income)
    {
        var updated = await _incomeService.UpdateAsync(id, income);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _incomeService.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpGet("{year:int}/{month:int}/total")]
    public async Task<ActionResult<decimal>> GetTotal(int year, int month)
    {
        var total = await _incomeService.GetTotalByMonthAsync(year, month);
        return Ok(total);
    }

    [HttpPut("{id:int}/receive")]
    public async Task<ActionResult> MarkAsReceived(int id)
    {
        var success = await _incomeService.MarkAsReceivedAsync(id);
        if (!success) return NotFound();
        return NoContent();
    }
}
