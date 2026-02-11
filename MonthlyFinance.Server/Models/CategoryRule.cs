namespace MonthlyFinance.Server.Models;

/// <summary>
/// Database entity for category rules - maps transaction descriptions to categories
/// </summary>
public class CategoryRuleEntity
{
    public int Id { get; set; }

    /// <summary>
    /// Pattern to match in transaction description (case-insensitive)
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Whether the pattern is a regex
    /// </summary>
    public bool IsRegex { get; set; } = false;

    /// <summary>
    /// Category ID to assign when pattern matches
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// Navigation property to Category
    /// </summary>
    public ExpenseCategory? Category { get; set; }

    /// <summary>
    /// Whether expenses matching this rule are mandatory
    /// </summary>
    public bool IsMandatory { get; set; } = false;

    /// <summary>
    /// Bank/source this rule applies to (null = all sources)
    /// </summary>
    public string? BankSource { get; set; }

    /// <summary>
    /// Priority for rule matching (higher = checked first)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Whether this rule is active
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// When the rule was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// When the rule was last used
    /// </summary>
    public DateTime? LastUsedAt { get; set; }

    /// <summary>
    /// How many times this rule has been matched
    /// </summary>
    public int MatchCount { get; set; } = 0;
}

/// <summary>
/// Enum for bank sources
/// </summary>
public static class BankSources
{
    public const string Revolut = "revolut";
    public const string BCR = "bcr";
    public const string BT = "bt";
    public const string Generic = "generic";
}
