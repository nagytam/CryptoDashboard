using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The spot Bitcoin ETFs from StockAnalysis, in etf/SpotBitcoinEtfs.txt.gz: the daily closing price and the shares traded of each
/// fund, one row per fund and day. The history grows with each run. Today is left out, since its trading is not finished.
/// This is trading volume, not net flows: the source does not publish the shares outstanding that a net flow needs. Rows:
/// Date;Ticker;Close;Volume
/// </summary>
internal sealed class EtfUpdater(HttpClient http)
{
    public const string Header = "Date;Ticker;Close;Volume";

    private const int Columns = 4;
    private const string HistoryUrl = "https://stockanalysis.com/api/symbol/e/";

    /// <summary>
    /// The spot Bitcoin ETFs, by their ticker symbol in lower case, as the source's address uses them. ARKB is left out: the source
    /// answers 400 for it, which failed every run since 16 December. Its stored rows are kept.
    /// </summary>
    public static readonly string[] Tickers = ["ibit", "fbtc", "bitb", "gbtc", "hodl", "brrr", "btco", "ezbc", "btcw"];

    /// <summary>Returns whether the file changed, and how many funds failed. A failed fund keeps its stored rows.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today)
    {
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var failures = 0;
        foreach (var ticker in Tickers)
        {
            try
            {
                using var history = await MarketHttp.GetJsonAsync(http, $"{HistoryUrl}{ticker}/history?range=1Y");
                foreach (var row in Rows(ticker.ToUpperInvariant(), history.RootElement.GetProperty("data"), today))
                {
                    table.Merge(row);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[etf] {ticker} failed: {ex.Message}");
                failures++;
            }
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[etf] changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>The rows of a fund's history: the closing price and volume of each day before today. The "t" property is the day (yyyy-MM-dd).</summary>
    internal static IEnumerable<string[]> Rows(string ticker, JsonElement data, DateOnly today)
    {
        foreach (var point in data.EnumerateArray())
        {
            if (!DateOnly.TryParse(point.GetProperty("t").GetString(), System.Globalization.CultureInfo.InvariantCulture, out var date) || date >= today)
            {
                continue;
            }

            yield return [TableFile.Cell(date), TableFile.Cell(ticker), TableFile.Cell(point.GetProperty("c").GetDecimal()), TableFile.Cell(point.GetProperty("v").GetDecimal())];
        }
    }
}
