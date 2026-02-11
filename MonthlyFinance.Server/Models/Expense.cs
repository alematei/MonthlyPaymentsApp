namespace MonthlyFinance.Server.Models;

public class Expense
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "RON";
    public decimal? RonAmount { get; set; }
    public decimal? ExchangeRate { get; set; }
    public DateTime Date { get; set; }
    public string? Description { get; set; }
    public bool IsRecurring { get; set; }
    public bool IsMandatory { get; set; }
    public bool IsPaid { get; set; }
    public DateTime? PaymentDate { get; set; }
    public int Month { get; set; }
    public int Year { get; set; }
}
