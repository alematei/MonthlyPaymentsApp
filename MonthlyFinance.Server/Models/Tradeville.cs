using System.Text.Json.Serialization;

namespace MonthlyFinance.Server.Models;

// Base command structure
public class TradevilleCommand
{
    [JsonPropertyName("cmd")]
    public string Cmd { get; set; } = string.Empty;

    [JsonPropertyName("prm")]
    public object? Prm { get; set; }
}

// Login
public class TradevilleLoginParams
{
    [JsonPropertyName("coduser")]
    public string CodUser { get; set; } = string.Empty;

    [JsonPropertyName("parola")]
    public string Parola { get; set; } = string.Empty;

    [JsonPropertyName("demo")]
    public bool Demo { get; set; } = true;
}

public class TradevilleLoginResponse
{
    [JsonPropertyName("cmd")]
    public string Cmd { get; set; } = string.Empty;

    [JsonPropertyName("OK")]
    public int OK { get; set; }

    [JsonPropertyName("prm")]
    public TradevilleLoginParams? Prm { get; set; }
}

// Portfolio
public class TradevillePortfolioParams
{
    [JsonPropertyName("data")]
    public string? Data { get; set; } = null;
}

public class TradevillePortfolioResponse
{
    [JsonPropertyName("cmd")]
    public string Cmd { get; set; } = string.Empty;

    [JsonPropertyName("OK")]
    public int OK { get; set; }

    [JsonPropertyName("data")]
    public TradevillePortfolioData? Data { get; set; }
}

public class TradevillePortfolioData
{
    [JsonPropertyName("Account")]
    public List<string> Account { get; set; } = new();

    [JsonPropertyName("Symbol")]
    public List<string> Symbol { get; set; } = new();

    [JsonPropertyName("Quantity")]
    public List<decimal> Quantity { get; set; } = new();

    [JsonPropertyName("AvgPrice")]
    public List<decimal> AvgPrice { get; set; } = new();

    [JsonPropertyName("MarketPrice")]
    public List<decimal> MarketPrice { get; set; } = new();

    [JsonPropertyName("PType")]
    public List<string> PType { get; set; } = new();

    [JsonPropertyName("Ccy")]
    public List<string> Ccy { get; set; } = new();
}

// Flattened portfolio item for display
public class PortfolioItem
{
    public string Account { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal MarketPrice { get; set; }
    public string PType { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;

    // Calculated properties
    public decimal TotalValue => Quantity * MarketPrice;
    public decimal TotalCost => Quantity * AvgPrice;
    public decimal ProfitLoss => TotalValue - TotalCost;
    public decimal ProfitLossPercent => TotalCost > 0 ? (ProfitLoss / TotalCost) * 100 : 0;
}

// Activity
public class TradevilleActivityParams
{
    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; } = null;

    [JsonPropertyName("dstart")]
    public string DStart { get; set; } = string.Empty;

    [JsonPropertyName("dend")]
    public string DEnd { get; set; } = string.Empty;
}

// Subscribe for real-time quotes
public class TradevilleSubscribeParams
{
    [JsonPropertyName("sym")]
    public string Sym { get; set; } = string.Empty;
}

// Quote update (push data)
public class TradevilleQuoteUpdate
{
    [JsonPropertyName("updtype")]
    public string UpdType { get; set; } = string.Empty;

    [JsonPropertyName("sim")]
    public string Symbol { get; set; } = string.Empty;

    [JsonPropertyName("pret")]
    public decimal Price { get; set; }

    [JsonPropertyName("bid")]
    public decimal Bid { get; set; }

    [JsonPropertyName("ask")]
    public decimal Ask { get; set; }

    [JsonPropertyName("cbid")]
    public int BidQuantity { get; set; }

    [JsonPropertyName("cask")]
    public int AskQuantity { get; set; }

    [JsonPropertyName("volz")]
    public long Volume { get; set; }

    [JsonPropertyName("valz")]
    public decimal Value { get; set; }

    [JsonPropertyName("ref")]
    public decimal ReferencePrice { get; set; }
}

// Orders
public class TradevilleOrdersParams
{
    [JsonPropertyName("symbol")]
    public string? Symbol { get; set; } = null;

    [JsonPropertyName("data")]
    public string? Data { get; set; } = null;
}

public class OrderItem
{
    public string Symbol { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public decimal Price { get; set; }
    public decimal Volume { get; set; }
    public int Trades { get; set; }
    public int Agres { get; set; }
    public decimal BidQ { get; set; }
    public decimal Bid { get; set; }
    public decimal Ask { get; set; }
    public decimal AskQ { get; set; }
}

// Activity
public class ActivityItem
{
    public DateTime Date { get; set; }
    public string OpType { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Price { get; set; }
    public decimal Commission { get; set; }
    public decimal Tax { get; set; }
    public decimal CashAmmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Market { get; set; } = string.Empty;
    public string Note { get; set; } = string.Empty;
    public decimal Profit { get; set; }

    // Calculated
    public decimal TotalValue => Quantity * Price;
}

// Generic API response
public class TradevilleResponse
{
    [JsonPropertyName("cmd")]
    public string Cmd { get; set; } = string.Empty;

    [JsonPropertyName("OK")]
    public int OK { get; set; }

    [JsonPropertyName("err")]
    public string? Error { get; set; }

    [JsonPropertyName("data")]
    public object? Data { get; set; }

    [JsonPropertyName("prm")]
    public object? Prm { get; set; }
}
