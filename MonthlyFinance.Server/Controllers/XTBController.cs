using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services.ImportingExternalData;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class XTBController(IXTBService xtbService, ILogger<XTBController> logger) : ControllerBase
{
    private readonly IXTBService _xtbService = xtbService;
    private readonly ILogger<XTBController> _logger = logger;

    [HttpPost("import")]
    public async Task<IActionResult> ImportFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "No file uploaded" });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".xlsx" && extension != ".xls")
        {
            return BadRequest(new { success = false, message = "Only Excel files (.xlsx, .xls) are supported" });
        }

        try
        {
            using var stream = file.OpenReadStream();
            var result = await _xtbService.ImportFromExcelAsync(stream);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.ErrorMessage });
            }

            return Ok(new
            {
                success = true,
                accountSummary = result.AccountSummary,
                operationsCount = result.CashOperations.Count,
                operations = result.CashOperations,
                summary = new
                {
                    totalDeposits = result.TotalDeposits,
                    totalWithdrawals = result.TotalWithdrawals,
                    totalStockPurchases = result.TotalStockPurchases,
                    totalStockSales = result.TotalStockSales,
                    totalInterest = result.TotalInterest,
                    totalDividends = result.TotalDividends,
                    totalTransfersIn = result.TotalTransfersIn,
                    totalTransfersOut = result.TotalTransfersOut,
                    netCashFlow = result.NetCashFlow
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import XTB file");
            return BadRequest(new { success = false, message = $"Import failed: {ex.Message}" });
        }
    }

    [HttpPost("import-path")]
    public async Task<IActionResult> ImportFromPath([FromBody] ImportPathRequest request)
    {
        if (string.IsNullOrEmpty(request.FilePath))
        {
            return BadRequest(new { success = false, message = "File path is required" });
        }

        if (!System.IO.File.Exists(request.FilePath))
        {
            return BadRequest(new { success = false, message = "File not found" });
        }

        try
        {
            var result = await _xtbService.ImportFromExcelAsync(request.FilePath);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.ErrorMessage });
            }

            return Ok(new
            {
                success = true,
                accountSummary = result.AccountSummary,
                operationsCount = result.CashOperations.Count,
                operations = result.CashOperations,
                summary = new
                {
                    totalDeposits = result.TotalDeposits,
                    totalWithdrawals = result.TotalWithdrawals,
                    totalStockPurchases = result.TotalStockPurchases,
                    totalStockSales = result.TotalStockSales,
                    totalInterest = result.TotalInterest,
                    totalDividends = result.TotalDividends,
                    totalTransfersIn = result.TotalTransfersIn,
                    totalTransfersOut = result.TotalTransfersOut,
                    netCashFlow = result.NetCashFlow
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to import XTB file from path");
            return BadRequest(new { success = false, message = $"Import failed: {ex.Message}" });
        }
    }
}

public class ImportPathRequest
{
    public string FilePath { get; set; } = string.Empty;
}
