using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater;

/// <summary>Daily candles from the Yahoo Finance chart API. Coins are quoted in USD, e.g. BTC-USD.</summary>
internal sealed class YahooCandleSource(HttpClient http) : ICandleSource
{
    private const string ChartUrl = "https://query1.finance.yahoo.com/v8/finance/chart";

    // The first day Yahoo has a candle for a coin (its first trade date). Yahoo's history for these coins reaches back
    // before --start, so their Yahoo files begin here, and a file that starts later is extended back to this day.
    private static readonly Dictionary<string, DateOnly> FirstDays = new()
    {
        ["BTCUSDT"] = new DateOnly(2014, 9, 17),
        ["ETHUSDT"] = new DateOnly(2017, 11, 9),
        ["SOLUSDT"] = new DateOnly(2020, 4, 10),
        ["XRPUSDT"] = new DateOnly(2017, 11, 9),
        ["ADAUSDT"] = new DateOnly(2017, 11, 9),
        ["DOGEUSDT"] = new DateOnly(2017, 11, 9),
        ["BCHUSDT"] = new DateOnly(2017, 11, 9),
        ["DOTUSDT"] = new DateOnly(2020, 8, 20),
        ["TRXUSDT"] = new DateOnly(2017, 11, 9),
        ["LTCUSDT"] = new DateOnly(2014, 9, 17),
    };

    public string Name => "Yahoo";

    public bool TradesEveryDay => true;

    public DateOnly? EarliestDay(string symbol)
    {
        if (FirstDays.TryGetValue(symbol, out var day))
        {
            return day;
        }

        return null;
    }

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to) =>
        FetchDailyCandlesAsync(http, YahooTicker(symbol), from, to);

    // "BTCUSDT" -> "BTC-USD". Yahoo quotes these pairs in USD.
    private static string YahooTicker(string symbol) =>
        symbol.EndsWith("USDT", StringComparison.Ordinal)
            ? $"{symbol[..^4]}-USD"
            : throw new ArgumentException($"Unsupported symbol: {symbol}");

    /// <summary>The daily candles of one Yahoo ticker from "from" to "to", both inclusive. Shared with the stock source.</summary>
    internal static async Task<List<(DateOnly Date, string Line)>> FetchDailyCandlesAsync(
        HttpClient http, string ticker, DateOnly from, DateOnly to)
    {
        // Yahoo's period2 is exclusive, so ask up to and including "to".
        var period1 = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var period2 = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();

        var url = $"{ChartUrl}/{Uri.EscapeDataString(ticker)}?period1={period1}&period2={period2}&interval=1d&events=history";
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement.GetProperty("chart");

        if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
        {
            throw new InvalidOperationException($"Yahoo error: {error.GetRawText()}");
        }

        var chartResult = root.GetProperty("result")[0];
        if (!chartResult.TryGetProperty("timestamp", out var timestamps) || timestamps.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var quote = chartResult.GetProperty("indicators").GetProperty("quote")[0];
        var opens = quote.GetProperty("open");
        var highs = quote.GetProperty("high");
        var lows = quote.GetProperty("low");
        var closes = quote.GetProperty("close");
        var volumes = quote.GetProperty("volume");

        var result = new List<(DateOnly, string)>();
        var index = 0;
        foreach (var timestamp in timestamps.EnumerateArray())
        {
            var position = index++;

            // Yahoo returns null for periods without data; skip those rows.
            if (opens[position].ValueKind != JsonValueKind.Number ||
                highs[position].ValueKind != JsonValueKind.Number ||
                lows[position].ValueKind != JsonValueKind.Number ||
                closes[position].ValueKind != JsonValueKind.Number)
            {
                continue;
            }

            var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(timestamp.GetInt64()).UtcDateTime);

            var line = string.Join(';',
                date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                FormatPrice(opens[position].GetDouble()),
                FormatPrice(highs[position].GetDouble()),
                FormatPrice(lows[position].GetDouble()),
                FormatPrice(closes[position].GetDouble()),
                volumes[position].ValueKind == JsonValueKind.Number
                    ? FormatPrice(volumes[position].GetDouble())
                    : "0");

            result.Add((date, line));
        }

        return result;
    }

    // Yahoo sends 32-bit floats (e.g. 7200.17431640625, which is 7200.174 at float precision).
    // Formatting the float's shortest round-trip string recovers the intended decimal value.
    // The result is written as plain decimal text (no exponent), which decimal.Parse in the app expects.
    private static string FormatPrice(double value)
    {
        var shortest = ((float)value).ToString("R", CultureInfo.InvariantCulture);
        var number = decimal.Parse(shortest, NumberStyles.Float, CultureInfo.InvariantCulture);
        return number.ToString(CultureInfo.InvariantCulture);
    }
}
