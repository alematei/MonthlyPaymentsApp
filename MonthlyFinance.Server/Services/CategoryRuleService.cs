using Microsoft.EntityFrameworkCore;
using MonthlyFinance.Server.Data;
using MonthlyFinance.Server.Models;
using System.Text.RegularExpressions;

namespace MonthlyFinance.Server.Services;

public interface ICategoryRuleService
{
    /// <summary>
    /// Get all active category rules
    /// </summary>
    Task<List<CategoryRuleEntity>> GetAllAsync();

    /// <summary>
    /// Get rules for a specific bank source
    /// </summary>
    Task<List<CategoryRuleEntity>> GetByBankSourceAsync(string? bankSource);

    /// <summary>
    /// Get a single rule by ID
    /// </summary>
    Task<CategoryRuleEntity?> GetByIdAsync(int id);

    /// <summary>
    /// Find matching rule for a description
    /// </summary>
    Task<CategoryRuleEntity?> FindMatchingRuleAsync(string description, string? bankSource = null);

    /// <summary>
    /// Apply rules to a list of transactions, returns unmatched transactions
    /// </summary>
    Task<List<ParsedTransaction>> ApplyRulesAsync(List<ParsedTransaction> transactions, string? bankSource = null);

    /// <summary>
    /// Create a new category rule
    /// </summary>
    Task<CategoryRuleEntity> CreateAsync(CategoryRuleEntity rule);

    /// <summary>
    /// Create a rule from a transaction description and category
    /// </summary>
    Task<CategoryRuleEntity> CreateFromTransactionAsync(string description, int categoryId, bool isMandatory = false, string? bankSource = null);

    /// <summary>
    /// Update an existing rule
    /// </summary>
    Task<CategoryRuleEntity> UpdateAsync(CategoryRuleEntity rule);

    /// <summary>
    /// Delete a rule
    /// </summary>
    Task DeleteAsync(int id);

    /// <summary>
    /// Increment match count and update last used date
    /// </summary>
    Task IncrementMatchCountAsync(int ruleId);

    /// <summary>
    /// Check if a pattern already exists
    /// </summary>
    Task<bool> PatternExistsAsync(string pattern, string? bankSource = null);
}

public class CategoryRuleService : ICategoryRuleService
{
    private readonly FinanceDbContext _context;
    private readonly ILogger<CategoryRuleService> _logger;

    public CategoryRuleService(FinanceDbContext context, ILogger<CategoryRuleService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<CategoryRuleEntity>> GetAllAsync()
    {
        return await _context.CategoryRules
            .Include(r => r.Category)
            .Where(r => r.IsActive)
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Pattern)
            .ToListAsync();
    }

    public async Task<List<CategoryRuleEntity>> GetByBankSourceAsync(string? bankSource)
    {
        return await _context.CategoryRules
            .Include(r => r.Category)
            .Where(r => r.IsActive && (r.BankSource == null || r.BankSource == bankSource))
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.Pattern)
            .ToListAsync();
    }

    public async Task<CategoryRuleEntity?> GetByIdAsync(int id)
    {
        return await _context.CategoryRules
            .Include(r => r.Category)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<CategoryRuleEntity?> FindMatchingRuleAsync(string description, string? bankSource = null)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var rules = await GetByBankSourceAsync(bankSource);

        foreach (var rule in rules)
        {
            bool matches;
            if (rule.IsRegex)
            {
                try
                {
                    matches = Regex.IsMatch(description, rule.Pattern, RegexOptions.IgnoreCase);
                }
                catch (RegexParseException)
                {
                    _logger.LogWarning("Invalid regex pattern in rule {RuleId}: {Pattern}", rule.Id, rule.Pattern);
                    continue;
                }
            }
            else
            {
                matches = description.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);
            }

            if (matches)
            {
                return rule;
            }
        }

        return null;
    }

    public async Task<List<ParsedTransaction>> ApplyRulesAsync(List<ParsedTransaction> transactions, string? bankSource = null)
    {
        var rules = await GetByBankSourceAsync(bankSource);
        var unmatchedTransactions = new List<ParsedTransaction>();
        var matchedRuleIds = new HashSet<int>();

        foreach (var transaction in transactions)
        {
            bool matched = false;

            foreach (var rule in rules)
            {
                bool matches;
                if (rule.IsRegex)
                {
                    try
                    {
                        matches = Regex.IsMatch(transaction.Description, rule.Pattern, RegexOptions.IgnoreCase);
                    }
                    catch (RegexParseException)
                    {
                        continue;
                    }
                }
                else
                {
                    matches = transaction.Description.Contains(rule.Pattern, StringComparison.OrdinalIgnoreCase);
                }

                if (matches)
                {
                    transaction.Category = rule.Category?.Name ?? "Necategorizat";
                    transaction.IsMandatory = rule.IsMandatory;
                    matchedRuleIds.Add(rule.Id);
                    matched = true;
                    break;
                }
            }

            if (!matched)
            {
                unmatchedTransactions.Add(transaction);
            }
        }

        // Update match counts for used rules
        foreach (var ruleId in matchedRuleIds)
        {
            await IncrementMatchCountAsync(ruleId);
        }

        return unmatchedTransactions;
    }

    public async Task<CategoryRuleEntity> CreateAsync(CategoryRuleEntity rule)
    {
        rule.CreatedAt = DateTime.Now;
        rule.IsActive = true;

        _context.CategoryRules.Add(rule);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Created category rule {RuleId} with pattern '{Pattern}' for category {CategoryId}",
            rule.Id, rule.Pattern, rule.CategoryId);

        return rule;
    }

    public async Task<CategoryRuleEntity> CreateFromTransactionAsync(string description, int categoryId, bool isMandatory = false, string? bankSource = null)
    {
        // Extract a reasonable pattern from the description
        // For merchants, we typically want the first significant word(s)
        var pattern = ExtractPattern(description);

        var rule = new CategoryRuleEntity
        {
            Pattern = pattern,
            CategoryId = categoryId,
            IsMandatory = isMandatory,
            BankSource = bankSource,
            IsRegex = false,
            Priority = 0,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        return await CreateAsync(rule);
    }

    public async Task<CategoryRuleEntity> UpdateAsync(CategoryRuleEntity rule)
    {
        _context.CategoryRules.Update(rule);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Updated category rule {RuleId}", rule.Id);
        return rule;
    }

    public async Task DeleteAsync(int id)
    {
        var rule = await _context.CategoryRules.FindAsync(id);
        if (rule != null)
        {
            _context.CategoryRules.Remove(rule);
            await _context.SaveChangesAsync();
            _logger.LogInformation("Deleted category rule {RuleId}", id);
        }
    }

    public async Task IncrementMatchCountAsync(int ruleId)
    {
        var rule = await _context.CategoryRules.FindAsync(ruleId);
        if (rule != null)
        {
            rule.MatchCount++;
            rule.LastUsedAt = DateTime.Now;
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> PatternExistsAsync(string pattern, string? bankSource = null)
    {
        return await _context.CategoryRules
            .AnyAsync(r => r.Pattern.ToLower() == pattern.ToLower() &&
                          (bankSource == null || r.BankSource == null || r.BankSource == bankSource));
    }

    /// <summary>
    /// Extract a meaningful pattern from a transaction description
    /// </summary>
    private static string ExtractPattern(string description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return description;

        // Clean up common prefixes
        var cleaned = description.Trim();

        // Remove common transaction prefixes
        var prefixes = new[] { "PLATA ", "PAYMENT ", "TRANSFER ", "POS ", "ATM ", "CARD " };
        foreach (var prefix in prefixes)
        {
            if (cleaned.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned[prefix.Length..].Trim();
            }
        }

        // Take the first significant part (usually merchant name)
        // Split by common delimiters and take first non-empty part
        var parts = cleaned.Split(new[] { " - ", " / ", " | ", "  " }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 0)
        {
            cleaned = parts[0].Trim();
        }

        // If too long, take first 2-3 words
        var words = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length > 3)
        {
            cleaned = string.Join(" ", words.Take(3));
        }

        // Remove trailing numbers (often transaction IDs)
        cleaned = Regex.Replace(cleaned, @"\s+\d+$", "").Trim();

        return cleaned.Length > 0 ? cleaned : description;
    }
}
