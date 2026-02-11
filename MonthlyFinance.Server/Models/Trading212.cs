using System.Text.Json.Serialization;

namespace MonthlyFinance.Server.Models;

// Account Summary
public class Trading212AccountSummary
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("totalValue")]
    public decimal TotalValue { get; set; }

    [JsonPropertyName("cash")]
    public Trading212Cash? Cash { get; set; }

    [JsonPropertyName("investments")]
    public Trading212Investments? Investments { get; set; }
}

public class Trading212Cash
{
    [JsonPropertyName("availableToTrade")]
    public decimal AvailableToTrade { get; set; }

    [JsonPropertyName("inPies")]
    public decimal InPies { get; set; }

    [JsonPropertyName("reservedForOrders")]
    public decimal ReservedForOrders { get; set; }
}

public class Trading212Investments
{
    [JsonPropertyName("currentValue")]
    public decimal CurrentValue { get; set; }

    [JsonPropertyName("totalCost")]
    public decimal TotalCost { get; set; }

    [JsonPropertyName("unrealizedProfitLoss")]
    public decimal UnrealizedProfitLoss { get; set; }

    [JsonPropertyName("realizedProfitLoss")]
    public decimal RealizedProfitLoss { get; set; }
}

// Positions
public class Trading212Position
{
    [JsonPropertyName("averagePricePaid")]
    public decimal AveragePricePaid { get; set; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("currentPrice")]
    public decimal CurrentPrice { get; set; }

    [JsonPropertyName("instrument")]
    public Trading212Instrument? Instrument { get; set; }

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("quantityAvailableForTrading")]
    public decimal QuantityAvailableForTrading { get; set; }

    [JsonPropertyName("quantityInPies")]
    public decimal QuantityInPies { get; set; }

    [JsonPropertyName("walletImpact")]
    public Trading212WalletImpact? WalletImpact { get; set; }

    // Calculated properties
    public decimal TotalValue => Quantity * CurrentPrice;
    public decimal TotalCost => Quantity * AveragePricePaid;
    public decimal ProfitLoss => TotalValue - TotalCost;
    public decimal ProfitLossPercent => TotalCost > 0 ? (ProfitLoss / TotalCost) * 100 : 0;
}

public class Trading212Instrument
{
    [JsonPropertyName("ticker")]
    public string Ticker { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("isin")]
    public string Isin { get; set; } = string.Empty;

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;
}

public class Trading212WalletImpact
{
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("currentValue")]
    public decimal CurrentValue { get; set; }

    [JsonPropertyName("totalCost")]
    public decimal TotalCost { get; set; }

    [JsonPropertyName("unrealizedProfitLoss")]
    public decimal UnrealizedProfitLoss { get; set; }

    [JsonPropertyName("fxImpact")]
    public decimal FxImpact { get; set; }
}

// Historical Orders
public class Trading212HistoricalOrder
{
    [JsonPropertyName("order")]
    public Trading212Order? Order { get; set; }

    [JsonPropertyName("fill")]
    public Trading212Fill? Fill { get; set; }
}

public class Trading212Order
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("ticker")]
    public string Ticker { get; set; } = string.Empty;

    [JsonPropertyName("side")]
    public string Side { get; set; } = string.Empty; // BUY, SELL

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // LIMIT, STOP, MARKET, STOP_LIMIT

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal? Quantity { get; set; }

    [JsonPropertyName("filledQuantity")]
    public decimal? FilledQuantity { get; set; }

    [JsonPropertyName("filledValue")]
    public decimal? FilledValue { get; set; }

    [JsonPropertyName("limitPrice")]
    public decimal? LimitPrice { get; set; }

    [JsonPropertyName("stopPrice")]
    public decimal? StopPrice { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("instrument")]
    public Trading212Instrument? Instrument { get; set; }
}

public class Trading212Fill
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("price")]
    public decimal Price { get; set; }

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("filledAt")]
    public DateTime FilledAt { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("walletImpact")]
    public Trading212FillWalletImpact? WalletImpact { get; set; }
}

public class Trading212FillWalletImpact
{
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("netValue")]
    public decimal NetValue { get; set; }

    [JsonPropertyName("realisedProfitLoss")]
    public decimal RealisedProfitLoss { get; set; }

    [JsonPropertyName("fxRate")]
    public decimal FxRate { get; set; }

    [JsonPropertyName("taxes")]
    public List<Trading212Tax> Taxes { get; set; } = new();
}

public class Trading212Tax
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;
}

// Dividends
public class Trading212Dividend
{
    [JsonPropertyName("ticker")]
    public string Ticker { get; set; } = string.Empty;

    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public decimal Quantity { get; set; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("amountInEuro")]
    public decimal AmountInEuro { get; set; }

    [JsonPropertyName("grossAmountPerShare")]
    public decimal GrossAmountPerShare { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;

    [JsonPropertyName("tickerCurrency")]
    public string TickerCurrency { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("paidOn")]
    public DateTime PaidOn { get; set; }

    [JsonPropertyName("instrument")]
    public Trading212Instrument? Instrument { get; set; }
}

// Transactions
public class Trading212Transaction
{
    [JsonPropertyName("reference")]
    public string Reference { get; set; } = string.Empty;

    [JsonPropertyName("dateTime")]
    public DateTime DateTime { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // WITHDRAW, DEPOSIT, FEE, TRANSFER

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;
}

// Tradable Instruments
public class Trading212TradableInstrument
{
    [JsonPropertyName("ticker")]
    public string Ticker { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("shortName")]
    public string ShortName { get; set; } = string.Empty;

    [JsonPropertyName("isin")]
    public string Isin { get; set; } = string.Empty;

    [JsonPropertyName("currencyCode")]
    public string CurrencyCode { get; set; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("addedOn")]
    public DateTime? AddedOn { get; set; }

    [JsonPropertyName("maxOpenQuantity")]
    public decimal? MaxOpenQuantity { get; set; }

    [JsonPropertyName("extendedHours")]
    public bool ExtendedHours { get; set; }

    [JsonPropertyName("workingScheduleId")]
    public long? WorkingScheduleId { get; set; }
}

// Exchanges
public class Trading212Exchange
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("workingSchedules")]
    public List<Trading212WorkingSchedule> WorkingSchedules { get; set; } = new();
}

public class Trading212WorkingSchedule
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("timeEvents")]
    public List<Trading212TimeEvent> TimeEvents { get; set; } = new();
}

public class Trading212TimeEvent
{
    [JsonPropertyName("date")]
    public DateTime Date { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // OPEN, CLOSE, BREAK_START, BREAK_END, etc.
}

// Paginated Response
public class Trading212PaginatedResponse<T>
{
    [JsonPropertyName("items")]
    public List<T> Items { get; set; } = new();

    [JsonPropertyName("nextPagePath")]
    public string? NextPagePath { get; set; }
}

// Pies
public class Trading212Pie
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("cash")]
    public decimal Cash { get; set; }

    [JsonPropertyName("progress")]
    public decimal? Progress { get; set; }

    [JsonPropertyName("status")]
    public string? Status { get; set; }

    [JsonPropertyName("result")]
    public Trading212InvestmentResult? Result { get; set; }

    [JsonPropertyName("dividendDetails")]
    public Trading212DividendDetails? DividendDetails { get; set; }
}

public class Trading212InvestmentResult
{
    [JsonPropertyName("priceAvgInvestedValue")]
    public decimal PriceAvgInvestedValue { get; set; }

    [JsonPropertyName("priceAvgValue")]
    public decimal PriceAvgValue { get; set; }

    [JsonPropertyName("priceAvgResult")]
    public decimal PriceAvgResult { get; set; }

    [JsonPropertyName("priceAvgResultCoef")]
    public decimal PriceAvgResultCoef { get; set; }
}

public class Trading212DividendDetails
{
    [JsonPropertyName("gained")]
    public decimal Gained { get; set; }

    [JsonPropertyName("inCash")]
    public decimal InCash { get; set; }

    [JsonPropertyName("reinvested")]
    public decimal Reinvested { get; set; }
}

public class Trading212PieDetails
{
    [JsonPropertyName("settings")]
    public Trading212PieSettings? Settings { get; set; }

    [JsonPropertyName("instruments")]
    public List<Trading212PieInstrument> Instruments { get; set; } = new();
}

public class Trading212PieSettings
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("icon")]
    public string? Icon { get; set; }

    [JsonPropertyName("goal")]
    public decimal? Goal { get; set; }

    [JsonPropertyName("initialInvestment")]
    public decimal? InitialInvestment { get; set; }

    [JsonPropertyName("dividendCashAction")]
    public string? DividendCashAction { get; set; }

    [JsonPropertyName("creationDate")]
    public DateTime? CreationDate { get; set; }

    [JsonPropertyName("endDate")]
    public DateTime? EndDate { get; set; }

    [JsonPropertyName("instrumentShares")]
    public Dictionary<string, decimal>? InstrumentShares { get; set; }

    [JsonPropertyName("publicUrl")]
    public string? PublicUrl { get; set; }
}

public class Trading212PieInstrument
{
    [JsonPropertyName("ticker")]
    public string Ticker { get; set; } = string.Empty;

    [JsonPropertyName("currentShare")]
    public decimal CurrentShare { get; set; }

    [JsonPropertyName("expectedShare")]
    public decimal ExpectedShare { get; set; }

    [JsonPropertyName("ownedQuantity")]
    public decimal OwnedQuantity { get; set; }

    [JsonPropertyName("result")]
    public Trading212InvestmentResult? Result { get; set; }

    [JsonPropertyName("issues")]
    public List<Trading212InstrumentIssue>? Issues { get; set; }
}

public class Trading212InstrumentIssue
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("severity")]
    public string Severity { get; set; } = string.Empty;
}
