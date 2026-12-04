using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater;

/// <summary>
/// Daily candles from Binance's public market data mirror: the same klines as api.binance.com, without its regional
/// restrictions. The pairs are named as the local symbol, e.g. BTCUSDT.
/// </summary>
internal sealed class BinanceCandleSource(HttpClient http) : ICandleSource
{
    private const string KlinesUrl = "https://data-api.binance.vision/api/v3/klines";
    private const int MaxCandlesPerRequest = 1000;
    private const long MillisecondsPerDay = 86_400_000;

    public string Name => "Binance";

    public bool TradesEveryDay => true;

    public DateOnly? EarliestDay(string symbol) => null;

    public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to) =>
        FetchDailyCandlesAsync(http, symbol, from, to);

    // Binance's daily klines come in pages of up to 1000 candles, oldest first. Each kline is an array:
    // [openTime, open, high, low, close, volume, closeTime, ...], with the prices as strings. Returns the candles from
    // "from" to "to", both inclusive.
    private static async Task<List<(DateOnly Date, string Line)>> FetchDailyCandlesAsync(
        HttpClient http, string pair, DateOnly from, DateOnly to)
    {
        var result = new List<(DateOnly, string)>();
        var startMs = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();

        // endTime is inclusive, so it is the last millisecond of "to".
        var endMs = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds() - 1;

        while (startMs <= endMs)
        {
            var url = $"{KlinesUrl}?symbol={Uri.EscapeDataString(pair)}&interval=1d"
                + $"&startTime={startMs}&endTime={endMs}&limit={MaxCandlesPerRequest}";
            using var response = await http.GetAsync(url);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var page = doc.RootElement.EnumerateArray().ToList();
            foreach (var kline in page)
            {
                var openMs = kline[0].GetInt64();
                var date = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(openMs).UtcDateTime);

                var line = string.Join(';',
                    date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    CandleText.FormatDecimalText(kline[1].GetString()),
                    CandleText.FormatDecimalText(kline[2].GetString()),
                    CandleText.FormatDecimalText(kline[3].GetString()),
                    CandleText.FormatDecimalText(kline[4].GetString()),
                    CandleText.FormatDecimalText(kline[5].GetString()));

                result.Add((date, line));
            }

            // A short page is the last one.
            if (page.Count < MaxCandlesPerRequest)
            {
                break;
            }

            startMs = page[^1][0].GetInt64() + MillisecondsPerDay;
        }

        return result;
    }
}
