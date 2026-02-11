namespace MonthlyFinance.Server.Models;

public class ExchangeRate
{
    public int Id { get; set; }
    public string FromCurrency { get; set; } = string.Empty;
    public string ToCurrency { get; set; } = "RON";
    public decimal Rate { get; set; }
    public DateTime Date { get; set; }
}
