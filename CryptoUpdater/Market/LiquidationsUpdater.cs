using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The liquidation orders of the perpetual-futures markets of OKX, one row per coin, hour and price band, in derivatives/Liquidations.txt.gz.
/// OKX's public endpoint shows the most recent filled liquidation orders, 100 at a time, and no more than a few pages back. Each run reads the
/// newest pages of each market back to the start of the previous hour and adds the value of each hour and band it read. An hour the run reads
/// only in part (because the page limit was reached before its start) is left as the last run stored it, so no hour is written short.
/// The file keeps every hour the runs have seen. Rows: Hour;Symbol;Price;LongUsd;ShortUsd, where Hour is "yyyy-MM-dd HH" in UTC.
/// </summary>
internal sealed class LiquidationsUpdater(HttpClient http)
{
    public const string Header = "Hour;Symbol;Price;LongUsd;ShortUsd";

    private const int Columns = 5;
    private const string InstrumentsUrl = "https://www.okx.com/api/v5/public/instruments?instType=SWAP&uly=";
    private const string OrdersUrl = "https://www.okx.com/api/v5/public/liquidation-orders?instType=SWAP&state=filled&limit=100&uly=";
    private const string HourFormat = "yyyy-MM-dd HH";

    // The page limit keeps the run polite and bounded: 10 pages of 100 orders per market.
    private const int MaxPages = 10;
    private const int DelayMilliseconds = 250;

    /// <summary>The OKX futures families (the underlying of each market), with the price step of the bands: a band is one step wide.</summary>
    internal static readonly (string Family, string Symbol, decimal Step)[] Markets =
    [
        ("BTC-USD", "BTCUSDT", 100m),
        ("ETH-USD", "ETHUSDT", 5m),
        ("SOL-USD", "SOLUSDT", 0.5m),
        ("XRP-USD", "XRPUSDT", 0.005m),
        ("DOGE-USD", "DOGEUSDT", 0.0005m),
    ];

    /// <summary>One liquidation order of one position, in US dollars, at its bankruptcy price.</summary>
    internal sealed record Order(DateTime Time, decimal Price, bool Long, decimal Usd);

    /// <summary>Returns whether the file changed, and how many markets failed. A failed market keeps its stored rows.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today, DateTime now)
    {
        var table = new TableFile(path, Header, keyColumns: 3, Columns);
        table.Load();
        var cutoff = now.Date.AddHours(now.Hour - 1);
        var failures = 0;
        foreach (var (family, symbol, step) in Markets)
        {
            try
            {
                var (orders, complete) = await ReadOrdersAsync(family, cutoff);
                var partialFrom = complete || orders.Count == 0 ? DateTime.MinValue : OldestHour(orders);
                var hours = Hours(orders, step, partialFrom);
                foreach (var row in hours.Select(pair => Row(pair.Key.Hour, symbol, pair.Key.Price, pair.Value)))
                {
                    table.Merge(row);
                }
            }
            catch (Exception ex)
            {
                failures++;
                Console.Error.WriteLine($"[liquidations {symbol}] failed: {ex.Message}");
            }

            await Task.Delay(DelayMilliseconds);
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[liquidations] {Markets.Length - failures} of {Markets.Length} market(s), changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>
    /// The orders of a market back to the cutoff, newest first. The flag is true when the cutoff was reached, and false when the page limit
    /// stopped the read first. The contract value comes from the instrument list, since an order's size is in contracts.
    /// </summary>
    private async Task<(List<Order> Orders, bool Complete)> ReadOrdersAsync(string family, DateTime cutoff)
    {
        var (contractValue, valueCurrency) = await ContractValueAsync(family);
        var orders = new List<Order>();
        long? after = null;
        for (var page = 0; page < MaxPages; page++)
        {
            using var json = await MarketHttp.GetJsonAsync(http, OrdersUrl + family + (after is { } ts ? $"&after={ts}" : string.Empty));
            var items = json.RootElement.GetProperty("data").EnumerateArray().ToList();
            var parsed = items.SelectMany(item => Parse(item, contractValue, valueCurrency)).ToList();
            if (parsed.Count == 0)
            {
                return (orders, Complete: true);
            }

            orders.AddRange(parsed);
            var oldest = parsed.Min(order => order.Time);
            if (oldest <= cutoff)
            {
                return (orders, Complete: true);
            }

            after = new DateTimeOffset(oldest, TimeSpan.Zero).ToUnixTimeMilliseconds();
            await Task.Delay(DelayMilliseconds);
        }

        return (orders, Complete: false);
    }

    private async Task<(decimal ContractValue, string Currency)> ContractValueAsync(string family)
    {
        using var json = await MarketHttp.GetJsonAsync(http, InstrumentsUrl + family);
        var instrument = json.RootElement.GetProperty("data").EnumerateArray()
            .First(item => item.GetProperty("instId").GetString() == family + "-SWAP");
        var value = decimal.Parse(instrument.GetProperty("ctVal").GetString()!, CultureInfo.InvariantCulture);
        return (value, instrument.GetProperty("ctValCcy").GetString()!);
    }

    /// <summary>
    /// The filled orders of one item: each detail is one order, its size in contracts, and its position is long or short. The USD value is
    /// the contracts times the contract value, and for a contract settled in the coin, times the bankruptcy price as well.
    /// </summary>
    internal static IEnumerable<Order> Parse(JsonElement item, decimal contractValue, string valueCurrency)
    {
        if (!item.TryGetProperty("details", out var details))
        {
            yield break;
        }

        foreach (var detail in details.EnumerateArray())
        {
            var position = detail.GetProperty("posSide").GetString();
            if (position is not ("long" or "short"))
            {
                continue;
            }

            var price = decimal.Parse(detail.GetProperty("bkPx").GetString()!, CultureInfo.InvariantCulture);
            var contracts = decimal.Parse(detail.GetProperty("sz").GetString()!, CultureInfo.InvariantCulture);
            var usd = contracts * contractValue * (valueCurrency == "USD" ? 1m : price);
            var time = DateTimeOffset.FromUnixTimeMilliseconds(long.Parse(detail.GetProperty("ts").GetString()!, CultureInfo.InvariantCulture)).UtcDateTime;
            yield return new Order(time, price, position == "long", usd);
        }
    }

    /// <summary>
    /// The totals of each hour and price band. When the read was cut short, the hour of its oldest order and the hours before it are left out,
    /// since the read may have started in the middle of them.
    /// </summary>
    internal static Dictionary<(DateTime Hour, decimal Price), (decimal Long, decimal Short)> Hours(IEnumerable<Order> orders, decimal step, DateTime partialFrom)
    {
        var totals = new Dictionary<(DateTime Hour, decimal Price), (decimal Long, decimal Short)>();
        foreach (var order in orders)
        {
            var hour = new DateTime(order.Time.Year, order.Time.Month, order.Time.Day, order.Time.Hour, 0, 0, DateTimeKind.Utc);
            if (partialFrom != DateTime.MinValue && hour <= partialFrom)
            {
                continue;
            }

            var band = Math.Floor(order.Price / step) * step;
            var key = (hour, band);
            totals.TryGetValue(key, out var sum);
            totals[key] = order.Long ? (sum.Long + order.Usd, sum.Short) : (sum.Long, sum.Short + order.Usd);
        }

        return totals;
    }

    private static DateTime OldestHour(IEnumerable<Order> orders)
    {
        var oldest = orders.Min(order => order.Time);
        return new DateTime(oldest.Year, oldest.Month, oldest.Day, oldest.Hour, 0, 0, DateTimeKind.Utc);
    }

    private static string[] Row(DateTime hour, string symbol, decimal price, (decimal Long, decimal Short) totals) =>
        [hour.ToString(HourFormat, CultureInfo.InvariantCulture), symbol, TableFile.Cell(price), TableFile.Cell(Math.Round(totals.Long, 2)), TableFile.Cell(Math.Round(totals.Short, 2))];
}
