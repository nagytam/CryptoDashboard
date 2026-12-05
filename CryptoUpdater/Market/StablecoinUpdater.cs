using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The stablecoins from DefiLlama: the total value of all of them by day (the full history on every run, in
/// stablecoins/TotalStablecoins.txt.gz), and the largest ones at each run (stablecoins/TopStablecoins.txt.gz, one row
/// per coin and day, with its price, which shows how far it is from the peg of 1 US dollar).
/// </summary>
internal sealed class StablecoinUpdater(HttpClient http)
{
    public const string TotalHeader = "Date;TotalUsd";
    public const string TopHeader = "Date;Symbol;Name;CirculatingUsd;Price";

    private const int TopCount = 10;
    private const string ChartUrl = "https://stablecoins.llama.fi/stablecoincharts/all";
    private const string ListUrl = "https://stablecoins.llama.fi/stablecoins?includePrices=true";

    /// <summary>Returns true when either file changed. Throws when a source fails, so the stored files are kept.</summary>
    public async Task<bool> UpdateAsync(string totalPath, string topPath, DateOnly today)
    {
        using var chart = await MarketHttp.GetJsonAsync(http, ChartUrl);
        var totals = TotalRows(chart.RootElement, today).ToList();
        if (totals.Count == 0)
        {
            throw new InvalidOperationException("DefiLlama returned no stablecoin totals.");
        }

        using var list = await MarketHttp.GetJsonAsync(http, ListUrl);
        var top = TopRows(today, list.RootElement).ToList();
        if (top.Count == 0)
        {
            throw new InvalidOperationException("DefiLlama returned no stablecoins.");
        }

        var totalTable = new TableFile(totalPath, TotalHeader, keyColumns: 1, columns: 2);
        totalTable.Load();
        foreach (var row in totals)
        {
            totalTable.Set(row);
        }

        var topTable = new TableFile(topPath, TopHeader, keyColumns: 2, columns: 5);
        topTable.Load();
        foreach (var row in top)
        {
            topTable.Set(row);
        }

        var changedTotals = await totalTable.SaveAsync();
        var changedTop = await topTable.SaveAsync();
        Console.WriteLine($"[stablecoins] {totals.Count} day(s), {top.Count} coin(s), changed: {changedTotals || changedTop}");
        return changedTotals || changedTop;
    }

    /// <summary>One row per day with the total circulating value in US dollars. Today is left out: its total is not final.</summary>
    internal static IEnumerable<string[]> TotalRows(JsonElement chart, DateOnly today)
    {
        foreach (var point in chart.EnumerateArray())
        {
            var date = MarketHttp.DayOf(long.Parse(point.GetProperty("date").GetString()!, CultureInfo.InvariantCulture));
            if (date >= today)
            {
                continue;
            }

            var total = point.GetProperty("totalCirculatingUSD").GetProperty("peggedUSD").GetDecimal();
            yield return [TableFile.Cell(date), TableFile.Cell(total)];
        }
    }

    /// <summary>The largest stablecoins by circulating value, with their price. A coin with no price has an empty cell.</summary>
    internal static IEnumerable<string[]> TopRows(DateOnly today, JsonElement list)
    {
        var coins = list.GetProperty("peggedAssets").EnumerateArray()
            .Select(coin => (
                Symbol: coin.GetProperty("symbol").GetString() ?? string.Empty,
                Name: coin.GetProperty("name").GetString() ?? string.Empty,
                Circulating: coin.TryGetProperty("circulating", out var circulating) && circulating.TryGetProperty("peggedUSD", out var usd) && usd.ValueKind == JsonValueKind.Number ? usd.GetDecimal() : (decimal?)null,
                Price: coin.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Number ? price.GetDecimal() : (decimal?)null))
            .Where(coin => coin.Symbol.Length > 0 && coin.Circulating is not null)
            .OrderByDescending(coin => coin.Circulating)
            .Take(TopCount);

        foreach (var coin in coins)
        {
            yield return [TableFile.Cell(today), TableFile.Cell(coin.Symbol), TableFile.Cell(coin.Name), TableFile.Cell(coin.Circulating), TableFile.Cell(coin.Price)];
        }
    }
}
