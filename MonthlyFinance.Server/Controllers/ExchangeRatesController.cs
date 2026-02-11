using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExchangeRatesController(IExchangeRateService exchangeRateService, IBnrExchangeRateService bnrExchangeRateService) : ControllerBase
{
    private readonly IExchangeRateService _exchangeRateService = exchangeRateService;
    private readonly IBnrExchangeRateService _bnrExchangeRateService = bnrExchangeRateService;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExchangeRate>>> GetAll()
    {
        var rates = await _exchangeRateService.GetAllAsync();
        return Ok(rates);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExchangeRate>> GetById(int id)
    {
        var rate = await _exchangeRateService.GetByIdAsync(id);
        if (rate == null) return NotFound();
        return Ok(rate);
    }

    [HttpGet("{from}/{to}")]
    public async Task<ActionResult<ExchangeRate>> GetRate(string from, string to)
    {
        var rate = await _exchangeRateService.GetRateAsync(from.ToUpper(), to.ToUpper());
        if (rate == null) return NotFound();
        return Ok(rate);
    }

    [HttpPost]
    public async Task<ActionResult<ExchangeRate>> Create(ExchangeRate rate)
    {
        var created = await _exchangeRateService.CreateAsync(rate);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ExchangeRate>> Update(int id, ExchangeRate rate)
    {
        var updated = await _exchangeRateService.UpdateAsync(id, rate);
        if (updated == null) return NotFound();
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> Delete(int id)
    {
        var deleted = await _exchangeRateService.DeleteAsync(id);
        if (!deleted) return NotFound();
        return NoContent();
    }

    [HttpGet("convert")]
    public async Task<ActionResult<decimal>> Convert([FromQuery] decimal amount, [FromQuery] string from, [FromQuery] string to)
    {
        var result = await _exchangeRateService.ConvertAsync(amount, from.ToUpper(), to.ToUpper());
        return Ok(result);
    }

    [HttpGet("bnr")]
    public async Task<ActionResult<BnrExchangeRates>> GetBnrRates()
    {
        var rates = await _bnrExchangeRateService.GetCurrentRatesAsync();
        if (rates == null)
        {
            return StatusCode(503, "Unable to fetch exchange rates from BNR");
        }
        return Ok(rates);
    }
}
