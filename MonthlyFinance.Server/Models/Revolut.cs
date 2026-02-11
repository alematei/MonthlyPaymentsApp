namespace MonthlyFinance.Server.Models;

public enum RevolutOperationType
{
    Unknown,
    Transfer,
    CardPayment,
    Exchange,
    ATM,
    Topup,
    Charge
}

public class RevolutOperation
{
    public string Type { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public DateTime StartedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Fee { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public decimal? Balance { get; set; }

    public RevolutOperationType OperationType => ParseOperationType(Type);

    public bool IsCompleted => State.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase);
    public bool IsPending => State.Equals("PENDING", StringComparison.OrdinalIgnoreCase);

    public bool IsIncome => Amount > 0;
    public bool IsExpense => Amount < 0;

    private static RevolutOperationType ParseOperationType(string type)
    {
        return type?.ToLowerInvariant() switch
        {
            "transfer" => RevolutOperationType.Transfer,
            "card payment" => RevolutOperationType.CardPayment,
            "exchange" => RevolutOperationType.Exchange,
            "atm" => RevolutOperationType.ATM,
            "topup" => RevolutOperationType.Topup,
            "charge" => RevolutOperationType.Charge,
            _ => RevolutOperationType.Unknown
        };
    }
}

public class RevolutImportResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public List<RevolutOperation> Operations { get; set; } = new();

    // EUR Operations
    public List<RevolutOperation> EUROperations => Operations
        .Where(o => o.Currency == "EUR")
        .ToList();

    // RON Operations
    public List<RevolutOperation> RONOperations => Operations
        .Where(o => o.Currency == "RON")
        .ToList();

    // Summary statistics for EUR
    public decimal TotalTransfersInEUR => Operations
        .Where(o => o.Currency == "EUR" && o.OperationType == RevolutOperationType.Transfer && o.Amount > 0)
        .Sum(o => o.Amount);

    public decimal TotalTransfersOutEUR => Operations
        .Where(o => o.Currency == "EUR" && o.OperationType == RevolutOperationType.Transfer && o.Amount < 0)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalCardPaymentsEUR => Operations
        .Where(o => o.Currency == "EUR" && o.OperationType == RevolutOperationType.CardPayment)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalExchangesInEUR => Operations
        .Where(o => o.Currency == "EUR" && o.OperationType == RevolutOperationType.Exchange && o.Amount > 0)
        .Sum(o => o.Amount);

    public decimal TotalExchangesOutEUR => Operations
        .Where(o => o.Currency == "EUR" && o.OperationType == RevolutOperationType.Exchange && o.Amount < 0)
        .Sum(o => Math.Abs(o.Amount));

    // Summary statistics for RON
    public decimal TotalTransfersInRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Transfer && o.Amount > 0)
        .Sum(o => o.Amount);

    public decimal TotalTransfersOutRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Transfer && o.Amount < 0)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalCardPaymentsRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.CardPayment)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalTopupsRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Topup)
        .Sum(o => o.Amount);

    public decimal TotalATMWithdrawalsRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.ATM)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalChargesRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Charge)
        .Sum(o => o.Fee);

    public decimal TotalExchangesInRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Exchange && o.Amount > 0)
        .Sum(o => o.Amount);

    public decimal TotalExchangesOutRON => Operations
        .Where(o => o.Currency == "RON" && o.OperationType == RevolutOperationType.Exchange && o.Amount < 0)
        .Sum(o => Math.Abs(o.Amount));

    // Net cash flow per currency
    public decimal NetCashFlowEUR => Operations
        .Where(o => o.Currency == "EUR")
        .Sum(o => o.Amount - o.Fee);

    public decimal NetCashFlowRON => Operations
        .Where(o => o.Currency == "RON")
        .Sum(o => o.Amount - o.Fee);
}
