using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services.ImportingExternalData;

public interface ITrading212Service
{
    bool IsConfigured { get; }
    string? Environment { get; }

    void Configure(string apiKey, string apiSecret, bool useLiveEnvironment = false);
    void ClearConfiguration();

    // Account
    Task<Trading212AccountSummary?> GetAccountSummaryAsync(CancellationToken cancellationToken = default);

    // Positions
    Task<List<Trading212Position>> GetPositionsAsync(string? ticker = null, CancellationToken cancellationToken = default);

    // Historical Data
    Task<Trading212PaginatedResponse<Trading212HistoricalOrder>> GetHistoricalOrdersAsync(
        string? ticker = null, int limit = 50, long? cursor = null, CancellationToken cancellationToken = default);
    Task<Trading212PaginatedResponse<Trading212Dividend>> GetDividendsAsync(
        string? ticker = null, int limit = 50, long? cursor = null, CancellationToken cancellationToken = default);
    Task<Trading212PaginatedResponse<Trading212Transaction>> GetTransactionsAsync(
        DateTime? fromTime = null, int limit = 50, string? cursor = null, CancellationToken cancellationToken = default);

    // Metadata
    Task<List<Trading212TradableInstrument>> GetInstrumentsAsync(CancellationToken cancellationToken = default);
    Task<List<Trading212Exchange>> GetExchangesAsync(CancellationToken cancellationToken = default);

    // Pies
    Task<List<Trading212Pie>> GetPiesAsync(CancellationToken cancellationToken = default);
    Task<Trading212PieDetails?> GetPieDetailsAsync(long pieId, CancellationToken cancellationToken = default);

    // Fetch all pages helper
    Task<List<Trading212HistoricalOrder>> GetAllHistoricalOrdersAsync(string? ticker = null, CancellationToken cancellationToken = default);
    Task<List<Trading212Dividend>> GetAllDividendsAsync(string? ticker = null, CancellationToken cancellationToken = default);
    Task<List<Trading212Transaction>> GetAllTransactionsAsync(DateTime? fromTime = null, CancellationToken cancellationToken = default);
}

public class Trading212Service(IHttpClientFactory httpClientFactory, ILogger<Trading212Service> logger) : ITrading212Service
{
    private const string DemoBaseUrl = "https://demo.trading212.com";
    private const string LiveBaseUrl = "https://live.trading212.com";

    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<Trading212Service> _logger = logger;

    private string? _apiKey;
    private string? _apiSecret;
    private bool _useLiveEnvironment;
    private string? _authHeader;

    public bool IsConfigured => !string.IsNullOrEmpty(_apiKey) && !string.IsNullOrEmpty(_apiSecret);
    public string? Environment => IsConfigured ? (_useLiveEnvironment ? "Live" : "Demo") : null;

    private string BaseUrl => _useLiveEnvironment ? LiveBaseUrl : DemoBaseUrl;

    public void Configure(string apiKey, string apiSecret, bool useLiveEnvironment = false)
    {
        _apiKey = apiKey;
        _apiSecret = apiSecret;
        _useLiveEnvironment = useLiveEnvironment;

        // Prepare Basic Authentication header
        _authHeader = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{apiKey}:{apiSecret}"));

        _logger.LogInformation("Trading212 configured for {Environment} environment", useLiveEnvironment ? "Live" : "Demo");
    }

    public void ClearConfiguration()
    {
        _apiKey = null;
        _apiSecret = null;
        _authHeader = null;
        _logger.LogInformation("Trading212 configuration cleared");
    }

    private HttpClient CreateClient()
    {
        var client = _httpClientFactory.CreateClient("Trading212");
        if (!string.IsNullOrEmpty(_authHeader))
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", _authHeader);
        }
        return client;
    }

    private async Task<T?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default) where T : class
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Trading212 is not configured. Call Configure() first.");
        }

        var url = endpoint.StartsWith("/") ? $"{BaseUrl}{endpoint}" : $"{BaseUrl}/api/v0/{endpoint}";

        try
        {
            _logger.LogDebug("GET {Url}", url);

            using var client = CreateClient();
            var response = await client.GetAsync(url, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Trading212 API error: {StatusCode} - {Content}", response.StatusCode, errorContent);

                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    throw new HttpRequestException($"Rate limit exceeded. Please wait before making more requests.");
                }

                return null;
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogDebug("Response: {Content}", content.Length > 500 ? content[..500] + "..." : content);

            return JsonSerializer.Deserialize<T>(content);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error calling Trading212 API: {Endpoint}", endpoint);
            throw;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Trading212 API response: {Endpoint}", endpoint);
            throw;
        }
    }

    // Account
    public async Task<Trading212AccountSummary?> GetAccountSummaryAsync(CancellationToken cancellationToken = default)
    {
        return await GetAsync<Trading212AccountSummary>("equity/account/summary", cancellationToken);
    }

    // Positions
    public async Task<List<Trading212Position>> GetPositionsAsync(string? ticker = null, CancellationToken cancellationToken = default)
    {
        var endpoint = "equity/positions";
        if (!string.IsNullOrEmpty(ticker))
        {
            endpoint += $"?ticker={Uri.EscapeDataString(ticker)}";
        }

        var result = await GetAsync<List<Trading212Position>>(endpoint, cancellationToken);
        return result ?? new List<Trading212Position>();
    }

    // Historical Orders
    public async Task<Trading212PaginatedResponse<Trading212HistoricalOrder>> GetHistoricalOrdersAsync(
        string? ticker = null, int limit = 50, long? cursor = null, CancellationToken cancellationToken = default)
    {
        var queryParams = new List<string> { $"limit={Math.Min(limit, 50)}" };

        if (!string.IsNullOrEmpty(ticker))
            queryParams.Add($"ticker={Uri.EscapeDataString(ticker)}");

        if (cursor.HasValue)
            queryParams.Add($"cursor={cursor.Value}");

        var endpoint = $"equity/history/orders?{string.Join("&", queryParams)}";

        var result = await GetAsync<Trading212PaginatedResponse<Trading212HistoricalOrder>>(endpoint, cancellationToken);
        return result ?? new Trading212PaginatedResponse<Trading212HistoricalOrder>();
    }

    // Dividends
    public async Task<Trading212PaginatedResponse<Trading212Dividend>> GetDividendsAsync(
        string? ticker = null, int limit = 50, long? cursor = null, CancellationToken cancellationToken = default)
    {
        var queryParams = new List<string> { $"limit={Math.Min(limit, 50)}" };

        if (!string.IsNullOrEmpty(ticker))
            queryParams.Add($"ticker={Uri.EscapeDataString(ticker)}");

        if (cursor.HasValue)
            queryParams.Add($"cursor={cursor.Value}");

        var endpoint = $"equity/history/dividends?{string.Join("&", queryParams)}";

        var result = await GetAsync<Trading212PaginatedResponse<Trading212Dividend>>(endpoint, cancellationToken);
        return result ?? new Trading212PaginatedResponse<Trading212Dividend>();
    }

    // Transactions
    public async Task<Trading212PaginatedResponse<Trading212Transaction>> GetTransactionsAsync(
        DateTime? fromTime = null, int limit = 50, string? cursor = null, CancellationToken cancellationToken = default)
    {
        var queryParams = new List<string> { $"limit={Math.Min(limit, 50)}" };

        if (fromTime.HasValue)
            queryParams.Add($"time={fromTime.Value:O}");

        if (!string.IsNullOrEmpty(cursor))
            queryParams.Add($"cursor={Uri.EscapeDataString(cursor)}");

        var endpoint = $"equity/history/transactions?{string.Join("&", queryParams)}";

        var result = await GetAsync<Trading212PaginatedResponse<Trading212Transaction>>(endpoint, cancellationToken);
        return result ?? new Trading212PaginatedResponse<Trading212Transaction>();
    }

    // Instruments
    public async Task<List<Trading212TradableInstrument>> GetInstrumentsAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<List<Trading212TradableInstrument>>("equity/metadata/instruments", cancellationToken);
        return result ?? new List<Trading212TradableInstrument>();
    }

    // Exchanges
    public async Task<List<Trading212Exchange>> GetExchangesAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<List<Trading212Exchange>>("equity/metadata/exchanges", cancellationToken);
        return result ?? new List<Trading212Exchange>();
    }

    // Pies
    public async Task<List<Trading212Pie>> GetPiesAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetAsync<List<Trading212Pie>>("equity/pies", cancellationToken);
        return result ?? new List<Trading212Pie>();
    }

    public async Task<Trading212PieDetails?> GetPieDetailsAsync(long pieId, CancellationToken cancellationToken = default)
    {
        return await GetAsync<Trading212PieDetails>($"equity/pies/{pieId}", cancellationToken);
    }

    // Helper methods to fetch all pages
    public async Task<List<Trading212HistoricalOrder>> GetAllHistoricalOrdersAsync(string? ticker = null, CancellationToken cancellationToken = default)
    {
        var allItems = new List<Trading212HistoricalOrder>();
        long? cursor = null;

        do
        {
            var response = await GetHistoricalOrdersAsync(ticker, 50, cursor, cancellationToken);
            allItems.AddRange(response.Items);

            // Extract cursor from nextPagePath if present
            cursor = ExtractCursorFromPath(response.NextPagePath);

            // Add delay to respect rate limits (6 req / 1 min)
            if (cursor.HasValue)
            {
                await Task.Delay(10000, cancellationToken); // 10 seconds between requests
            }
        } while (cursor.HasValue);

        return allItems;
    }

    public async Task<List<Trading212Dividend>> GetAllDividendsAsync(string? ticker = null, CancellationToken cancellationToken = default)
    {
        var allItems = new List<Trading212Dividend>();
        long? cursor = null;

        do
        {
            var response = await GetDividendsAsync(ticker, 50, cursor, cancellationToken);
            allItems.AddRange(response.Items);

            cursor = ExtractCursorFromPath(response.NextPagePath);

            if (cursor.HasValue)
            {
                await Task.Delay(10000, cancellationToken);
            }
        } while (cursor.HasValue);

        return allItems;
    }

    public async Task<List<Trading212Transaction>> GetAllTransactionsAsync(DateTime? fromTime = null, CancellationToken cancellationToken = default)
    {
        var allItems = new List<Trading212Transaction>();
        string? cursor = null;

        do
        {
            var response = await GetTransactionsAsync(fromTime, 50, cursor, cancellationToken);
            allItems.AddRange(response.Items);

            cursor = ExtractStringCursorFromPath(response.NextPagePath);

            if (!string.IsNullOrEmpty(cursor))
            {
                await Task.Delay(10000, cancellationToken);
            }
        } while (!string.IsNullOrEmpty(cursor));

        return allItems;
    }

    private static long? ExtractCursorFromPath(string? nextPagePath)
    {
        if (string.IsNullOrEmpty(nextPagePath))
            return null;

        var uri = new Uri(nextPagePath, UriKind.RelativeOrAbsolute);
        var query = uri.IsAbsoluteUri ? uri.Query : nextPagePath.Contains('?') ? nextPagePath[(nextPagePath.IndexOf('?'))..] : "";

        var queryParams = System.Web.HttpUtility.ParseQueryString(query);
        var cursorValue = queryParams["cursor"];

        if (long.TryParse(cursorValue, out var cursor))
            return cursor;

        return null;
    }

    private static string? ExtractStringCursorFromPath(string? nextPagePath)
    {
        if (string.IsNullOrEmpty(nextPagePath))
            return null;

        var query = nextPagePath.Contains('?') ? nextPagePath[(nextPagePath.IndexOf('?'))..] : "";
        var queryParams = System.Web.HttpUtility.ParseQueryString(query);

        return queryParams["cursor"];
    }
}
