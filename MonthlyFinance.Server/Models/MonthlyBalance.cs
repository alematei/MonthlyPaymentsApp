namespace MonthlyFinance.Server.Models;

public class MonthlyBalance
{
    public int Month { get; set; }
    public int Year { get; set; }

    public decimal TotalIncome { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalMandatoryExpenses { get; set; }
    public decimal TotalOptionalExpenses { get; set; }
    public decimal TotalInvestments { get; set; }

    public decimal NetBalance => TotalIncome - TotalExpenses - TotalInvestments;
    public decimal Savings => TotalIncome - TotalMandatoryExpenses;
    public decimal AvailableForInvestment => Savings - TotalOptionalExpenses;
    public decimal SavingsRate => TotalIncome > 0 ? (Savings / TotalIncome) * 100 : 0;
    public decimal DebtRatio => TotalIncome > 0 ? (TotalMandatoryExpenses / TotalIncome) * 100 : 0;
}
