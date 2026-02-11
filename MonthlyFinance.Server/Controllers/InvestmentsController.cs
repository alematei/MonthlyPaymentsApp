using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvestmentsController(IInvestmentService investmentService) : ControllerBase
{
    private readonly IInvestmentService _investmentService = investmentService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Investment>>> GetAll()
    {
        var investments = await _investmentService.GetAllAsync();
        return Ok(investments);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Investment>> GetById(int id)
    {
        var investment = await _investmentService.GetByIdAsync(id);
        if (investment == null) return NotFound();
        return Ok(investment);
    }

    [HttpPost]
    public async Task<ActionResult<Investment>> Create(Investment investment)
    {
        var created = await _investmentService.CreateAsync(investment);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<Investment>> Update(int id, Investment investment)
    {
        var updated = await _investmentService.UpdateAsync(id, investment);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _investmentService.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpGet("portfolio")]
    public async Task<ActionResult<decimal>> GetPortfolioValue()
    {
        var total = await _investmentService.GetTotalPortfolioValueAsync();
        return Ok(total);
    }

    [HttpGet("portfolio/ron")]
    public async Task<ActionResult<decimal>> GetRonPortfolioValue()
    {
        var total = await _investmentService.GetTotalRonPortfolioValueAsync();
        return Ok(total);
    }
}
