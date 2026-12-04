using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater;

/// <summary>
/// Daily candles from Coinbase Exchange's public market data API. It quotes the pairs in USD, e.g. BTC-USD, and returns
/// at most 300 candles per request.
/// </summary>
internal sealed class CoinbaseCandleSource(HttpClient http) : ICandleSource
{
    private const string ProductsUrl = "https://api.exchange.coinbase.com/products";
    private const int MaxCandlesPerRequest = 300;
    private const int DailyGranularitySeconds = 86_400;

    // Coinbase allows about 10 public requests per second; stay well under that.
    private const int DelayMilliseconds = 350;

    public string Name => "Coinbase";

    public bool TradesEveryDay => true;

    public DateOnly? EarliestDay(string symbol) => null;

    // Coinbase has no USD market for these symbols (checked when they were added): TRX-USD returns NotFound.
    private static readonly HashSet<string> UnlistedSymbols = new(StringComparer.Ordinal) { "TRXUSDT" };

    public bool Lists(string symbol) => !UnlistedSymbols.Contains(symbol);

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to) =>
        FetchDailyCandlesAsync(http, Product(symbol), from, to);

    // "BTCUSDT" -> "BTC-USD". Coinbase quotes the pair in USD.
    private static string Product(string symbol) =>
        symbol.EndsWith("USDT", StringComparison.Ordinal)
            ? $"{symbol[..^4]}-USD"
            : throw new ArgumentException($"Unsupported symbol: {symbol}");

    // Coinbase returns the daily candles of a product as [time, low, high, open, close, volume] arrays, newest first,
    // with the time as Unix seconds at the start of the UTC day. At most 300 come back per request, so the range is
    // walked backwards in windows of 299 days: with the boundary candle the window still fits in one request.
    // Products that did not trade yet return an empty array for the older windows.
    private static async Task<List<(DateOnly Date, string Line)>> FetchDailyCandlesAsync(
        HttpClient http, string product, DateOnly from, DateOnly to)
    {
        var result = new List<(DateOnly, string)>();
        var windowEnd = to;
        var isFirstRequest = true;

        while (windowEnd >= from)
        {
            var windowStart = windowEnd.AddDays(-(MaxCandlesPerRequest - 2));
            if (windowStart < from)
            {
                windowStart = from;
            }

            if (!isFirstRequest)
            {
                await Task.Delay(DelayMilliseconds);
            }
            isFirstRequest = false;

            // The end is the day after the window, so the candle of its last day is included and the filter below drops it.
            var url = $"{ProductsUrl}/{Uri.EscapeDataString(product)}/candles?granularity={DailyGranularitySeconds}"
                + $"&start={windowStart:yyyy-MM-dd}T00:00:00Z&end={windowEnd.AddDays(1):yyyy-MM-dd}T00:00:00Z";
            using var response = await http.GetAsync(url);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            foreach (var candle in doc.RootElement.EnumerateArray())
            {
                var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(candle[0].GetInt64()).UtcDateTime);
                if (date < from || date > to)
                {
                    continue;
                }

                var line = string.Join(';',
                    date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    CandleText.FormatDecimalText(candle[3].GetRawText()),
                    CandleText.FormatDecimalText(candle[2].GetRawText()),
                    CandleText.FormatDecimalText(candle[1].GetRawText()),
                    CandleText.FormatDecimalText(candle[4].GetRawText()),
                    CandleText.FormatDecimalText(candle[5].GetRawText()));

                result.Add((date, line));
            }

            windowEnd = windowStart.AddDays(-1);
        }

        return result;
    }
}
