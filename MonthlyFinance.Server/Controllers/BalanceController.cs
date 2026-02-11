using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BalanceController(ICalculationService calculationService) : ControllerBase
{
    private readonly ICalculationService _calculationService = calculationService;

    [HttpGet("{year:int}/{month:int}")]
    public async Task<ActionResult<MonthlyBalance>> GetMonthlyBalance(int year, int month)
    {
        var balance = await _calculationService.GetMonthlyBalanceAsync(year, month);
        return Ok(balance);
    }

    [HttpGet("{year:int}")]
    public async Task<ActionResult<IEnumerable<MonthlyBalance>>> GetYearlyBalances(int year)
    {
        var balances = await _calculationService.GetYearlyBalancesAsync(year);
        return Ok(balances);
    }

    [HttpGet("{year:int}/average-expense")]
    public async Task<ActionResult<decimal>> GetAverageExpense(int year)
    {
        var average = await _calculationService.CalculateAverageMonthlyExpenseAsync(year);
        return Ok(average);
    }

    [HttpGet("{year:int}/average-income")]
    public async Task<ActionResult<decimal>> GetAverageIncome(int year)
    {
        var average = await _calculationService.CalculateAverageMonthlyIncomeAsync(year);
        return Ok(average);
    }

    [HttpGet("{year:int}/total-savings")]
    public async Task<ActionResult<decimal>> GetTotalSavings(int year)
    {
        var savings = await _calculationService.CalculateTotalSavingsAsync(year);
        return Ok(savings);
    }

    [HttpGet("{year:int}/{month:int}/expenses-by-category")]
    public async Task<ActionResult<Dictionary<string, decimal>>> GetExpensesByCategory(int year, int month)
    {
        var expenses = await _calculationService.GetExpensesByCategoryAsync(year, month);
        return Ok(expenses);
    }

    [HttpGet("{year:int}/{month:int}/income-by-source")]
    public async Task<ActionResult<Dictionary<string, decimal>>> GetIncomeBySource(int year, int month)
    {
        var income = await _calculationService.GetIncomeBySourceAsync(year, month);
        return Ok(income);
    }
}
