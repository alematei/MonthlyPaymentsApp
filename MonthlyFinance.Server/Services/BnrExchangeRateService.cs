using System.Globalization;
using System.Xml.Linq;
using MonthlyFinance.Server.Models;

namespace MonthlyFinance.Server.Services;

public class BnrExchangeRateService(HttpClient httpClient) : IBnrExchangeRateService
{
    private readonly HttpClient _httpClient = httpClient;
    private const string BnrUrl = "https://www.bnr.ro/nbrfxrates.xml";

    public async Task<BnrExchangeRates?> GetCurrentRatesAsync()
    {
        var response = await _httpClient.GetAsync(BnrUrl);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var xmlContent = await response.Content.ReadAsStringAsync();
        return ParseBnrXml(xmlContent);
    }

    private static BnrExchangeRates? ParseBnrXml(string xmlContent)
    {
        var doc = XDocument.Parse(xmlContent);
        XNamespace ns = "http://www.bnr.ro/xsd";

        var cube = doc.Descendants(ns + "Cube").FirstOrDefault();
        if (cube == null)
        {
            return null;
        }

        var dateAttr = cube.Attribute("date")?.Value;
        if (!DateTime.TryParse(dateAttr, out var date))
        {
            date = DateTime.UtcNow.Date;
        }

        var rates = cube.Elements(ns + "Rate")
            .ToDictionary(
                r => r.Attribute("currency")?.Value ?? string.Empty,
                r => decimal.TryParse(r.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var rate) ? rate : 0m
            );

        return new BnrExchangeRates
        {
            Date = date,
            USD = rates.GetValueOrDefault("USD"),
            EUR = rates.GetValueOrDefault("EUR"),
            GBP = rates.GetValueOrDefault("GBP")
        };
    }
}
