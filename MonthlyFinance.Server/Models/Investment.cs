using MonthlyFinance.Server.Enums;

namespace MonthlyFinance.Server.Models;

public class Investment
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "RON";
    public decimal? CurrentValue { get; set; }
    public string? Description { get; set; }
    public PlatformaInvestitie? OnPlatform { get; set; }
    public decimal? RonAmount { get; set; }
    public decimal? RonCurrentValue { get; set; }
    public decimal? ProfitAmount { get; set; }
    public decimal? RonProfitAmount { get; set; }
    public decimal? ProfitPercentage { get; set; }
    public DateTime? LastSyncDate { get; set; }
}
