using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The perpetual-futures figures of each coin from Binance: the funding rate (the average of the rates settled in a day), the
/// open interest in US dollars and the long/short account ratio, one row per market and day in derivatives/Derivatives.txt.gz.
/// Binance keeps the open interest and the ratio for the last 30 days only, so the file keeps every day the runs have seen.
/// The first run of a market pages back through the funding history to 2020, and later runs read only the newest page.
/// Rows: Date;Symbol;FundingRate;OpenInterestUsd;LongShortRatio
/// </summary>
internal sealed class DerivativesUpdater(HttpClient http)
{
    public const string Header = "Date;Symbol;FundingRate;OpenInterestUsd;LongShortRatio";

    private const int Columns = 5;
    private const int FundingPageLimit = 500;
    private const string FundingUrl = "https://fapi.binance.com/fapi/v1/fundingRate";
    private const string OpenInterestUrl = "https://fapi.binance.com/futures/data/openInterestHist";
    private const string LongShortUrl = "https://fapi.binance.com/futures/data/globalLongShortAccountRatio";
    private static readonly DateOnly BackfillFrom = new(2020, 1, 1);

    // The sources are polite: a short pause between the requests.
    private const int DelayMilliseconds = 250;

    /// <summary>The symbols of the Binance perpetual-futures markets, in the trading-pair form the dashboard uses.</summary>
    internal static readonly string[] Symbols = ["BTCUSDT", "ETHUSDT", "SOLUSDT", "XRPUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "TRXUSDT", "LTCUSDT"];

    /// <summary>
    /// Returns true when the stored file changed. A market whose source fails keeps its stored rows, and the failures are counted.
    /// When Binance refuses the address (HTTP 451), the run stops at the first refused market and is not counted as a failure: the stored rows are kept.
    /// </summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today)
    {
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var failures = 0;
        var unavailable = false;
        foreach (var symbol in Symbols)
        {
            try
            {
                await UpdateMarketAsync(table, symbol, today);
            }
            catch (SourceUnavailableException ex)
            {
                // Binance refuses every market from this address, so there is nothing more to try.
                Console.Error.WriteLine($"[derivatives] {ex.Message} Skipped; the stored rows are kept.");
                unavailable = true;
                break;
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[derivatives {symbol}] failed: {ex.Message}");
            }

            await Task.Delay(DelayMilliseconds * 3);
        }

        var changed = await table.SaveAsync();
        if (unavailable)
        {
            Console.WriteLine($"[derivatives] source unavailable from this address, changed: {changed} -> {path}");
            return (changed, failures);
        }

        Console.WriteLine($"[derivatives] {Symbols.Length - failures} of {Symbols.Length} market(s), changed: {changed} -> {path}");
        return (changed, failures);
    }

    private async Task UpdateMarketAsync(TableFile table, string symbol, DateOnly today)
    {
        var funding = await FetchFundingAsync(symbol, backfill: !table.Any(cells => cells[1] == symbol));
        foreach (var row in FundingRows(symbol, funding.Entries, today, dropOldestDay: funding.Truncated))
        {
            table.Merge(row);
        }

        using var openInterest = await MarketHttp.GetJsonAsync(http, $"{OpenInterestUrl}?symbol={symbol}&period=1d&limit=500");
        foreach (var row in OpenInterestRows(symbol, openInterest.RootElement, today))
        {
            table.Merge(row);
        }

        await Task.Delay(DelayMilliseconds);
        using var longShort = await MarketHttp.GetJsonAsync(http, $"{LongShortUrl}?symbol={symbol}&period=1d&limit=500");
        foreach (var row in LongShortRows(symbol, longShort.RootElement, today))
        {
            table.Merge(row);
        }
    }

    /// <summary>The funding entries, newest first, and whether the list was cut short by the page limit (its oldest day may then be partial).</summary>
    private async Task<(List<(DateTime Time, decimal Rate)> Entries, bool Truncated)> FetchFundingAsync(string symbol, bool backfill)
    {
        var entries = new List<(DateTime Time, decimal Rate)>();
        long? endTime = null;
        while (true)
        {
            var url = $"{FundingUrl}?symbol={symbol}&limit={FundingPageLimit}" + (endTime is { } end ? $"&endTime={end}" : string.Empty);
            using var page = await MarketHttp.GetJsonAsync(http, url);
            var items = page.RootElement.EnumerateArray().ToList();
            var parsed = items.Select(item => (
                Time: DateTimeOffset.FromUnixTimeMilliseconds(item.GetProperty("fundingTime").GetInt64()).UtcDateTime,
                Rate: decimal.Parse(item.GetProperty("fundingRate").GetString()!, CultureInfo.InvariantCulture))).ToList();
            entries.AddRange(parsed);

            var reachedStart = parsed.Count > 0 && DateOnly.FromDateTime(parsed.Min(e => e.Time)) <= BackfillFrom;
            if (!backfill || parsed.Count < FundingPageLimit || reachedStart)
            {
                return (entries, Truncated: !backfill && parsed.Count == FundingPageLimit);
            }

            endTime = parsed.Min(e => e.Time).Subtract(DateTime.UnixEpoch).Ticks / TimeSpan.TicksPerMillisecond - 1;
            await Task.Delay(DelayMilliseconds);
        }
    }

    /// <summary>
    /// One row per day with the average funding rate of the day. Today is left out: its rates are not all settled. When the
    /// list was cut short, the oldest day is left out too, since the page may have started in the middle of it.
    /// </summary>
    internal static IEnumerable<string[]> FundingRows(string symbol, IEnumerable<(DateTime Time, decimal Rate)> entries, DateOnly today, bool dropOldestDay)
    {
        var days = entries
            .GroupBy(entry => DateOnly.FromDateTime(entry.Time))
            .OrderBy(group => group.Key)
            .ToList();
        if (dropOldestDay && days.Count > 0)
        {
            days.RemoveAt(0);
        }

        foreach (var day in days.Where(day => day.Key < today))
        {
            var average = Math.Round(day.Average(entry => entry.Rate), 10, MidpointRounding.ToEven);
            yield return [TableFile.Cell(day.Key), symbol, TableFile.Cell(average), "", ""];
        }
    }

    /// <summary>One row per day with the open interest in US dollars at the end of the day. Today is left out.</summary>
    internal static IEnumerable<string[]> OpenInterestRows(string symbol, JsonElement openInterest, DateOnly today)
    {
        foreach (var item in openInterest.EnumerateArray())
        {
            var date = MarketHttp.DayOf(item.GetProperty("timestamp").GetInt64() / 1000);
            if (date >= today)
            {
                continue;
            }

            var value = decimal.Parse(item.GetProperty("sumOpenInterestValue").GetString()!, CultureInfo.InvariantCulture);
            yield return [TableFile.Cell(date), symbol, "", TableFile.Cell(value), ""];
        }
    }

    /// <summary>One row per day with the ratio of accounts with a long position to accounts with a short one. Today is left out.</summary>
    internal static IEnumerable<string[]> LongShortRows(string symbol, JsonElement longShort, DateOnly today)
    {
        foreach (var item in longShort.EnumerateArray())
        {
            var date = MarketHttp.DayOf(item.GetProperty("timestamp").GetInt64() / 1000);
            if (date >= today)
            {
                continue;
            }

            var ratio = decimal.Parse(item.GetProperty("longShortRatio").GetString()!, CultureInfo.InvariantCulture);
            yield return [TableFile.Cell(date), symbol, "", "", TableFile.Cell(ratio)];
        }
    }
}
