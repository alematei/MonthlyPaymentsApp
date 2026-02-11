using Microsoft.AspNetCore.Mvc;
using MonthlyFinance.Server.Models;
using MonthlyFinance.Server.Services;

namespace MonthlyFinance.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ImportController(ICsvImportService csvImportService) : ControllerBase
{
    private readonly ICsvImportService _csvImportService = csvImportService;

    /// <summary>
    /// Get all available bank statement templates
    /// </summary>
    [HttpGet("templates")]
    public ActionResult<IEnumerable<BankStatementTemplate>> GetTemplates()
    {
        var templates = _csvImportService.GetTemplates();
        return Ok(templates);
    }

    /// <summary>
    /// Get a specific template by ID
    /// </summary>
    [HttpGet("templates/{templateId}")]
    public ActionResult<BankStatementTemplate> GetTemplate(string templateId)
    {
        var template = _csvImportService.GetTemplate(templateId);
        if (template == null)
            return NotFound($"Template '{templateId}' not found");

        return Ok(template);
    }

    /// <summary>
    /// Preview CSV parsing without importing
    /// </summary>
    [HttpPost("preview")]
    public ActionResult<CsvImportResult> PreviewCsv([FromBody] CsvImportRequest request)
    {
        var template = _csvImportService.GetTemplate(request.TemplateId);
        if (template == null)
            return BadRequest($"Template '{request.TemplateId}' not found");

        var result = _csvImportService.ParseCsv(request.CsvContent, template);
        return Ok(result);
    }

    /// <summary>
    /// Import CSV as expenses
    /// </summary>
    [HttpPost("expenses")]
    public async Task<ActionResult<CsvImportResult>> ImportExpenses([FromBody] CsvImportRequest request)
    {
        var template = _csvImportService.GetTemplate(request.TemplateId);
        if (template == null)
            return BadRequest($"Template '{request.TemplateId}' not found");

        // First parse the CSV
        var parseResult = _csvImportService.ParseCsv(request.CsvContent, template);
        if (!parseResult.Success || parseResult.Transactions.Count == 0)
        {
            return BadRequest(parseResult);
        }

        // Then import the transactions
        var importResult = await _csvImportService.ImportTransactionsAsync(parseResult.Transactions);
        return Ok(importResult);
    }
}
