using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface ITradevilleWebSocketService
{
    event EventHandler<string>? OnMessageReceived;
    event EventHandler<string>? OnError;
    event EventHandler? OnConnected;
    event EventHandler? OnDisconnected;
    event EventHandler<TradevilleQuoteUpdate>? OnQuoteUpdate;
    event EventHandler<List<PortfolioItem>>? OnPortfolioReceived;
    event EventHandler<List<ActivityItem>>? OnActivityReceived;
    event EventHandler<List<OrderItem>>? OnOrdersReceived;
    event EventHandler<bool>? OnLoginResult;

    bool IsConnected { get; }
    bool IsLoggedIn { get; }
    string? LoggedInUser { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync(CancellationToken cancellationToken = default);
    Task SendAsync(string message, CancellationToken cancellationToken = default);
    Task SendAsync<T>(T data, CancellationToken cancellationToken = default);

    // Tradeville specific commands
    Task LoginAsync(string username, string password, bool isDemo = false, CancellationToken cancellationToken = default);
    Task GetPortfolioAsync(string? date = null, CancellationToken cancellationToken = default);
    Task SubscribeAsync(string symbols, CancellationToken cancellationToken = default);
    Task GetActivityAsync(string? symbol, string startDate, string endDate, CancellationToken cancellationToken = default);
    Task GetOrdersAsync(string? symbol = null, string? startDate = null, CancellationToken cancellationToken = default);
}

public class TradevilleWebSocketService(ILogger<TradevilleWebSocketService> logger) : ITradevilleWebSocketService, IDisposable
{
    private const string WebSocketUrl = "wss://api.tradeville.ro:443";
    private const string SubProtocol = "apitv";

    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _receiveCts;
    private readonly ILogger<TradevilleWebSocketService> _logger = logger;

    public event EventHandler<string>? OnMessageReceived;
    public event EventHandler<string>? OnError;
    public event EventHandler? OnConnected;
    public event EventHandler? OnDisconnected;
    public event EventHandler<TradevilleQuoteUpdate>? OnQuoteUpdate;
    public event EventHandler<List<PortfolioItem>>? OnPortfolioReceived;
    public event EventHandler<List<ActivityItem>>? OnActivityReceived;
    public event EventHandler<List<OrderItem>>? OnOrdersReceived;
    public event EventHandler<bool>? OnLoginResult;

    public bool IsConnected => _webSocket?.State == WebSocketState.Open;
    public bool IsLoggedIn { get; private set; }
    public string? LoggedInUser { get; private set; }

    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (IsConnected)
        {
            _logger.LogWarning("WebSocket is already connected");
            return;
        }

        try
        {
            _webSocket?.Dispose();
            _webSocket = new ClientWebSocket();
            _webSocket.Options.AddSubProtocol(SubProtocol);

            _logger.LogInformation("Connecting to Tradeville WebSocket at {Url} with protocol {Protocol}",
                WebSocketUrl, SubProtocol);

            await _webSocket.ConnectAsync(new Uri(WebSocketUrl), cancellationToken);

            _logger.LogInformation("Successfully connected to Tradeville WebSocket");
            OnConnected?.Invoke(this, EventArgs.Empty);

            // Start receiving messages
            _receiveCts = new CancellationTokenSource();
            _ = ReceiveMessagesAsync(_receiveCts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Tradeville WebSocket");
            OnError?.Invoke(this, $"Connection failed: {ex.Message}");
            throw;
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        if (_webSocket == null || _webSocket.State != WebSocketState.Open)
        {
            return;
        }

        try
        {
            _receiveCts?.Cancel();

            await _webSocket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Client disconnecting",
                cancellationToken);

            _logger.LogInformation("Disconnected from Tradeville WebSocket");
            OnDisconnected?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error disconnecting from Tradeville WebSocket");
        }
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken = default)
    {
        if (_webSocket == null || _webSocket.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("WebSocket is not connected");
        }

        var bytes = Encoding.UTF8.GetBytes(message);
        var segment = new ArraySegment<byte>(bytes);

        _logger.LogDebug("Sending message: {Message}", message);
        await _webSocket.SendAsync(segment, WebSocketMessageType.Text, true, cancellationToken);
    }

    public async Task SendAsync<T>(T data, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(data);
        await SendAsync(json, cancellationToken);
    }

    // Tradeville specific commands
    public async Task LoginAsync(string username, string password, bool isDemo = false, CancellationToken cancellationToken = default)
    {
        var command = new
        {
            cmd = "login",
            prm = new
            {
                coduser = username,
                parola = password,
                demo = isDemo
            }
        };

        LoggedInUser = username;
        await SendAsync(command, cancellationToken);
    }

    public async Task GetPortfolioAsync(string? date = null, CancellationToken cancellationToken = default)
    {
        var command = new
        {
            cmd = "Portfolio",
            prm = new
            {
                data = date ?? "null"
            }
        };

        await SendAsync(command, cancellationToken);
    }

    public async Task SubscribeAsync(string symbols, CancellationToken cancellationToken = default)
    {
        var command = new
        {
            cmd = "subscribe",
            prm = new { },
            sym = symbols
        };

        await SendAsync(command, cancellationToken);
    }

    public async Task GetActivityAsync(string? symbol, string startDate, string endDate, CancellationToken cancellationToken = default)
    {
        var command = new
        {
            cmd = "Activity",
            prm = new
            {
                symbol = symbol,
                dstart = startDate,
                dend = endDate
            }
        };

        await SendAsync(command, cancellationToken);
    }

    public async Task GetOrdersAsync(string? symbol = null, string? startDate = null, CancellationToken cancellationToken = default)
    {
        var command = new
        {
            cmd = "Orders",
            prm = new
            {
                symbol = symbol,
                data = startDate
            }
        };

        await SendAsync(command, cancellationToken);
    }

    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        var messageBuilder = new StringBuilder();

        try
        {
            while (_webSocket?.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var segment = new ArraySegment<byte>(buffer);
                var result = await _webSocket.ReceiveAsync(segment, cancellationToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger.LogInformation("WebSocket closed by server");
                    OnDisconnected?.Invoke(this, EventArgs.Empty);
                    break;
                }

                var chunk = Encoding.UTF8.GetString(buffer, 0, result.Count);
                messageBuilder.Append(chunk);

                if (result.EndOfMessage)
                {
                    var message = messageBuilder.ToString();
                    messageBuilder.Clear();

                    _logger.LogDebug("Received message: {Message}", message);
                    OnMessageReceived?.Invoke(this, message);

                    // Process specific message types
                    ProcessMessage(message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Receive loop cancelled");
        }
        catch (WebSocketException ex)
        {
            _logger.LogError(ex, "WebSocket error while receiving");
            OnError?.Invoke(this, $"WebSocket error: {ex.Message}");
            OnDisconnected?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while receiving messages");
            OnError?.Invoke(this, $"Unexpected error: {ex.Message}");
        }
    }

    private void ProcessMessage(string message)
    {
        try
        {
            using var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;

            // Check for error
            if (root.TryGetProperty("err", out var errElement))
            {
                var error = errElement.GetString();
                _logger.LogWarning("Tradeville API error: {Error}", error);
                OnError?.Invoke(this, error ?? "Unknown error");
                return;
            }

            // Get command type
            if (!root.TryGetProperty("cmd", out var cmdElement))
            {
                // Check if it's a quote update (push data)
                if (root.TryGetProperty("updtype", out _))
                {
                    ProcessQuoteUpdate(message);
                }
                return;
            }

            var cmd = cmdElement.GetString();

            switch (cmd)
            {
                case "login":
                    ProcessLoginResponse(root);
                    break;
                case "Portfolio":
                    ProcessPortfolioResponse(root);
                    break;
                case "Activity":
                    ProcessActivityResponse(root);
                    break;
                case "Orders":
                    ProcessOrdersResponse(root);
                    break;
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse message: {Message}", message);
        }
    }

    private void ProcessLoginResponse(JsonElement root)
    {
        if (root.TryGetProperty("OK", out var okElement) && okElement.GetInt32() == 1)
        {
            IsLoggedIn = true;
            _logger.LogInformation("Login successful for user: {User}", LoggedInUser);
            OnLoginResult?.Invoke(this, true);
        }
        else
        {
            IsLoggedIn = false;
            LoggedInUser = null;
            _logger.LogWarning("Login failed");
            OnLoginResult?.Invoke(this, false);
        }
    }

    private void ProcessPortfolioResponse(JsonElement root)
    {
        try
        {
            if (!root.TryGetProperty("data", out var dataElement))
            {
                return;
            }

            var portfolioItems = new List<PortfolioItem>();

            // Parse columnar data format
            var accounts = dataElement.TryGetProperty("Account", out var accEl)
                ? accEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var symbols = dataElement.TryGetProperty("Symbol", out var symEl)
                ? symEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var quantities = dataElement.TryGetProperty("Quantity", out var qtyEl)
                ? qtyEl.EnumerateArray().Select(x => x.GetDecimal()).ToList()
                : new List<decimal>();
            var avgPrices = dataElement.TryGetProperty("AvgPrice", out var avgEl)
                ? avgEl.EnumerateArray().Select(x => x.GetDecimal()).ToList()
                : new List<decimal>();
            var marketPrices = dataElement.TryGetProperty("MarketPrice", out var mktEl)
                ? mktEl.EnumerateArray().Select(x => x.GetDecimal()).ToList()
                : new List<decimal>();
            var pTypes = dataElement.TryGetProperty("PType", out var ptEl)
                ? ptEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var currencies = dataElement.TryGetProperty("Ccy", out var ccyEl)
                ? ccyEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();

            for (int i = 0; i < symbols.Count; i++)
            {
                portfolioItems.Add(new PortfolioItem
                {
                    Account = i < accounts.Count ? accounts[i] : "",
                    Symbol = symbols[i],
                    Quantity = i < quantities.Count ? quantities[i] : 0,
                    AvgPrice = i < avgPrices.Count ? avgPrices[i] : 0,
                    MarketPrice = i < marketPrices.Count ? marketPrices[i] : 0,
                    PType = i < pTypes.Count ? pTypes[i] : "",
                    Currency = i < currencies.Count ? currencies[i] : ""
                });
            }

            _logger.LogInformation("Received portfolio with {Count} items", portfolioItems.Count);
            OnPortfolioReceived?.Invoke(this, portfolioItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse portfolio response");
        }
    }

    private void ProcessQuoteUpdate(string message)
    {
        try
        {
            var quote = JsonSerializer.Deserialize<TradevilleQuoteUpdate>(message);
            if (quote != null)
            {
                OnQuoteUpdate?.Invoke(this, quote);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse quote update");
        }
    }

    private void ProcessActivityResponse(JsonElement root)
    {
        try
        {
            if (!root.TryGetProperty("data", out var dataElement))
            {
                return;
            }

            var activityItems = new List<ActivityItem>();

            // Parse columnar data format
            var dates = dataElement.TryGetProperty("Date", out var dateEl)
                ? dateEl.EnumerateArray().Select(x => DateTime.TryParse(x.GetString(), out var d) ? d : DateTime.MinValue).ToList()
                : new List<DateTime>();
            var opTypes = dataElement.TryGetProperty("OpType", out var opEl)
                ? opEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var symbols = dataElement.TryGetProperty("Symbol", out var symEl)
                ? symEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var quantities = dataElement.TryGetProperty("Quantity", out var qtyEl)
                ? qtyEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var prices = dataElement.TryGetProperty("Price", out var priceEl)
                ? priceEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var commissions = dataElement.TryGetProperty("Commission", out var commEl)
                ? commEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var taxes = dataElement.TryGetProperty("Tax", out var taxEl)
                ? taxEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var cashAmounts = dataElement.TryGetProperty("CashAmmount", out var cashEl)
                ? cashEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var currencies = dataElement.TryGetProperty("Ccy", out var ccyEl)
                ? ccyEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var markets = dataElement.TryGetProperty("Market", out var mktEl)
                ? mktEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var notes = dataElement.TryGetProperty("Note", out var noteEl)
                ? noteEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var profits = dataElement.TryGetProperty("Profit", out var profEl)
                ? profEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();

            for (int i = 0; i < dates.Count; i++)
            {
                activityItems.Add(new ActivityItem
                {
                    Date = i < dates.Count ? dates[i] : DateTime.MinValue,
                    OpType = i < opTypes.Count ? opTypes[i] : "",
                    Symbol = i < symbols.Count ? symbols[i] : "",
                    Quantity = i < quantities.Count ? quantities[i] : 0,
                    Price = i < prices.Count ? prices[i] : 0,
                    Commission = i < commissions.Count ? commissions[i] : 0,
                    Tax = i < taxes.Count ? taxes[i] : 0,
                    CashAmmount = i < cashAmounts.Count ? cashAmounts[i] : 0,
                    Currency = i < currencies.Count ? currencies[i] : "",
                    Market = i < markets.Count ? markets[i] : "",
                    Note = i < notes.Count ? notes[i] : "",
                    Profit = i < profits.Count ? profits[i] : 0
                });
            }

            _logger.LogInformation("Received activity with {Count} items", activityItems.Count);
            OnActivityReceived?.Invoke(this, activityItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse activity response");
        }
    }

    private void ProcessOrdersResponse(JsonElement root)
    {
        try
        {
            if (!root.TryGetProperty("data", out var dataElement))
            {
                return;
            }

            var orderItems = new List<OrderItem>();

            // Parse columnar data format
            var symbols = dataElement.TryGetProperty("Symbol", out var symEl)
                ? symEl.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var dates = dataElement.TryGetProperty("Date", out var dateEl)
                ? dateEl.EnumerateArray().Select(x => DateTime.TryParse(x.GetString(), out var d) ? d : DateTime.MinValue).ToList()
                : new List<DateTime>();
            var prices = dataElement.TryGetProperty("Price", out var priceEl)
                ? priceEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var volumes = dataElement.TryGetProperty("Volume", out var volEl)
                ? volEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var trades = dataElement.TryGetProperty("Trades", out var tradeEl)
                ? tradeEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : 0).ToList()
                : new List<int>();
            var agres = dataElement.TryGetProperty("Agres", out var agresEl)
                ? agresEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetInt32() : 0).ToList()
                : new List<int>();
            var bidQs = dataElement.TryGetProperty("BidQ", out var bidQEl)
                ? bidQEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var bids = dataElement.TryGetProperty("Bid", out var bidEl)
                ? bidEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var asks = dataElement.TryGetProperty("Ask", out var askEl)
                ? askEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();
            var askQs = dataElement.TryGetProperty("AskQ", out var askQEl)
                ? askQEl.EnumerateArray().Select(x => x.ValueKind == JsonValueKind.Number ? x.GetDecimal() : 0).ToList()
                : new List<decimal>();

            for (int i = 0; i < symbols.Count; i++)
            {
                orderItems.Add(new OrderItem
                {
                    Symbol = symbols[i],
                    Date = i < dates.Count ? dates[i] : DateTime.MinValue,
                    Price = i < prices.Count ? prices[i] : 0,
                    Volume = i < volumes.Count ? volumes[i] : 0,
                    Trades = i < trades.Count ? trades[i] : 0,
                    Agres = i < agres.Count ? agres[i] : 0,
                    BidQ = i < bidQs.Count ? bidQs[i] : 0,
                    Bid = i < bids.Count ? bids[i] : 0,
                    Ask = i < asks.Count ? asks[i] : 0,
                    AskQ = i < askQs.Count ? askQs[i] : 0
                });
            }

            _logger.LogInformation("Received orders with {Count} items", orderItems.Count);
            OnOrdersReceived?.Invoke(this, orderItems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to parse orders response");
        }
    }

    public void Dispose()
    {
        _receiveCts?.Cancel();
        _receiveCts?.Dispose();
        _webSocket?.Dispose();
    }
}
