namespace MonthlyFinance.Server.Models;

// Cash Operation types from XTB
public enum XtbCashOperationType
{
    Unknown,
    Deposit,
    Withdrawal,
    StockPurchase,
    StockSale,
    SubaccountTransfer,
    FreeFundsInterest,
    Dividend,
    Commission,
    Fee
}

// Cash Operation from XTB account statement
public class XtbCashOperation
{
    public long Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateTime Time { get; set; }
    public string Comment { get; set; } = string.Empty;
    public string? Symbol { get; set; }
    public decimal Amount { get; set; }

    // Parsed type
    public XtbCashOperationType OperationType => ParseOperationType(Type);

    // Parsed stock info from comment (for stock purchases/sales)
    public XtbStockInfo? StockInfo => ParseStockInfo();

    private static XtbCashOperationType ParseOperationType(string type)
    {
        return type?.ToLowerInvariant() switch
        {
            "deposit" => XtbCashOperationType.Deposit,
            "withdrawal" => XtbCashOperationType.Withdrawal,
            "stock purchase" => XtbCashOperationType.StockPurchase,
            "stock sale" => XtbCashOperationType.StockSale,
            "subaccount transfer" => XtbCashOperationType.SubaccountTransfer,
            "free-funds interest" => XtbCashOperationType.FreeFundsInterest,
            "dividend" => XtbCashOperationType.Dividend,
            "commission" => XtbCashOperationType.Commission,
            "fee" => XtbCashOperationType.Fee,
            _ => XtbCashOperationType.Unknown
        };
    }

    private XtbStockInfo? ParseStockInfo()
    {
        if (OperationType != XtbCashOperationType.StockPurchase &&
            OperationType != XtbCashOperationType.StockSale)
            return null;

        // Parse comments like "OPEN BUY 0.4027 @ 568.20" or "OPEN BUY 67/67.1629 @ 6.7220"
        try
        {
            var comment = Comment?.Trim() ?? "";

            // Extract action (BUY/SELL)
            var isBuy = comment.Contains("BUY", StringComparison.OrdinalIgnoreCase);
            var isSell = comment.Contains("SELL", StringComparison.OrdinalIgnoreCase);

            if (!isBuy && !isSell) return null;

            // Find quantity and price - pattern: "quantity @ price" or "partial/total @ price"
            var atIndex = comment.IndexOf('@');
            if (atIndex < 0) return null;

            var beforeAt = comment[..atIndex].Trim();
            var afterAt = comment[(atIndex + 1)..].Trim();

            // Extract quantity (last number before @)
            var parts = beforeAt.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var quantityPart = parts.Length > 0 ? parts[^1] : "";

            // Handle partial fills like "67/67.1629"
            if (quantityPart.Contains('/'))
            {
                quantityPart = quantityPart.Split('/')[0];
            }

            if (!decimal.TryParse(quantityPart, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var quantity))
                return null;

            // Extract price (first number after @)
            var priceParts = afterAt.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var pricePart = priceParts.Length > 0 ? priceParts[0] : "";

            if (!decimal.TryParse(pricePart, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var price))
                return null;

            return new XtbStockInfo
            {
                Symbol = Symbol ?? "",
                Quantity = quantity,
                Price = price,
                IsBuy = isBuy,
                TotalValue = Math.Abs(Amount)
            };
        }
        catch
        {
            return null;
        }
    }
}

public class XtbStockInfo
{
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public bool IsBuy { get; set; }
    public decimal TotalValue { get; set; }
}

// Account summary from XTB statement header
public class XtbAccountSummary
{
    public string AccountHolder { get; set; } = string.Empty;
    public long AccountNumber { get; set; }
    public string Currency { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public decimal Equity { get; set; }
    public decimal Margin { get; set; }
    public decimal FreeMargin { get; set; }
    public decimal MarginLevel { get; set; }
    public DateTime ReportDate { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
}

// Import result
public class XtbImportResult
{
    public bool Success { get; set; }
    public string? ErrorMessage { get; set; }
    public XtbAccountSummary? AccountSummary { get; set; }
    public List<XtbCashOperation> CashOperations { get; set; } = new();

    // Summary statistics
    public decimal TotalDeposits => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.Deposit)
        .Sum(o => o.Amount);

    public decimal TotalWithdrawals => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.Withdrawal)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalStockPurchases => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.StockPurchase)
        .Sum(o => Math.Abs(o.Amount));

    public decimal TotalStockSales => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.StockSale)
        .Sum(o => o.Amount);

    public decimal TotalInterest => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.FreeFundsInterest)
        .Sum(o => o.Amount);

    public decimal TotalDividends => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.Dividend)
        .Sum(o => o.Amount);

    public decimal TotalTransfersIn => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.SubaccountTransfer && o.Amount > 0)
        .Sum(o => o.Amount);

    public decimal TotalTransfersOut => CashOperations
        .Where(o => o.OperationType == XtbCashOperationType.SubaccountTransfer && o.Amount < 0)
        .Sum(o => Math.Abs(o.Amount));

    public decimal NetCashFlow => CashOperations.Sum(o => o.Amount);
}
