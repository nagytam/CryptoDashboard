using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The top-trader position ratio and the taker buy/sell volume ratio of each Binance perpetual-futures market, one row per market and
/// day, in derivatives/LongShortRatios.txt.gz. Binance keeps both for the last 30 days only, so the file keeps every day the runs have seen.
/// Rows: Date;Symbol;TopTraderLongShortRatio;TakerBuySellRatio
/// </summary>
internal sealed class DerivativeRatiosUpdater(HttpClient http)
{
    public const string Header = "Date;Symbol;TopTraderLongShortRatio;TakerBuySellRatio";

    private const int Columns = 4;
    private const string TopTraderUrl = "https://fapi.binance.com/futures/data/topLongShortPositionRatio";
    private const string TakerUrl = "https://fapi.binance.com/futures/data/takerlongshortRatio";

    // The sources are polite: a short pause between the requests.
    private const int DelayMilliseconds = 250;

    /// <summary>Returns true when the stored file changed. A market whose source fails keeps its stored rows, and the failures are counted.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today)
    {
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var failures = 0;
        foreach (var symbol in DerivativesUpdater.Symbols)
        {
            try
            {
                using var topTrader = await MarketHttp.GetJsonAsync(http, $"{TopTraderUrl}?symbol={symbol}&period=1d&limit=500");
                foreach (var row in TopTraderRows(symbol, topTrader.RootElement, today))
                {
                    table.Merge(row);
                }

                await Task.Delay(DelayMilliseconds);
                using var taker = await MarketHttp.GetJsonAsync(http, $"{TakerUrl}?symbol={symbol}&period=1d&limit=500");
                foreach (var row in TakerRows(symbol, taker.RootElement, today))
                {
                    table.Merge(row);
                }
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[derivatives ratios {symbol}] failed: {ex.Message}");
            }

            await Task.Delay(DelayMilliseconds * 2);
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[derivatives ratios] {DerivativesUpdater.Symbols.Length - failures} of {DerivativesUpdater.Symbols.Length} market(s), changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>One row per day with the ratio of the positions of the top traders that are long to those that are short. Today is left out.</summary>
    internal static IEnumerable<string[]> TopTraderRows(string symbol, JsonElement ratios, DateOnly today) =>
        DailyRows(symbol, ratios, "longShortRatio", today, topTrader: true);

    /// <summary>One row per day with the buy volume to sell volume of the market orders. Today is left out.</summary>
    internal static IEnumerable<string[]> TakerRows(string symbol, JsonElement ratios, DateOnly today) =>
        DailyRows(symbol, ratios, "buySellRatio", today, topTrader: false);

    private static IEnumerable<string[]> DailyRows(string symbol, JsonElement ratios, string property, DateOnly today, bool topTrader)
    {
        foreach (var item in ratios.EnumerateArray())
        {
            var date = MarketHttp.DayOf(item.GetProperty("timestamp").GetInt64() / 1000);
            if (date >= today)
            {
                continue;
            }

            var ratio = decimal.Parse(item.GetProperty(property).GetString()!, CultureInfo.InvariantCulture);
            yield return topTrader
                ? [TableFile.Cell(date), symbol, TableFile.Cell(ratio), ""]
                : [TableFile.Cell(date), symbol, "", TableFile.Cell(ratio)];
        }
    }
}
