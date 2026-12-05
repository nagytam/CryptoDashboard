using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The Ethereum network from the Blockscout explorer, in network/Ethereum.txt.gz. The daily transaction counts come from
/// Blockscout's chart, one row a day. The gas prices and the base fee are read at the time of the run and stored in the
/// row of that day. Rows: Date;Transactions;GasSlowGwei;GasAverageGwei;GasFastGwei;BaseFeeGwei
/// </summary>
internal sealed class EthereumUpdater(HttpClient http)
{
    public const string Header = "Date;Transactions;GasSlowGwei;GasAverageGwei;GasFastGwei;BaseFeeGwei";

    private const int Columns = 6;
    private const string ChartUrl = "https://eth.blockscout.com/api/v2/stats/charts/transactions";
    private const string StatsUrl = "https://eth.blockscout.com/api/v2/stats";
    private const string BlocksUrl = "https://eth.blockscout.com/api/v2/blocks?type=block";

    private const decimal WeiPerGwei = 1_000_000_000m;

    /// <summary>Returns true when the stored file changed. Throws when a source fails, so the stored file is kept.</summary>
    public async Task<bool> UpdateAsync(string path, DateOnly today)
    {
        using var chart = await MarketHttp.GetJsonAsync(http, ChartUrl);
        using var stats = await MarketHttp.GetJsonAsync(http, StatsUrl);
        using var blocks = await MarketHttp.GetJsonAsync(http, BlocksUrl);

        var table = new TableFile(path, Header, keyColumns: 1, Columns);
        table.Load();
        foreach (var row in ChartRows(chart.RootElement, today))
        {
            table.Merge(row);
        }

        table.Merge(TodayRow(today, stats.RootElement, blocks.RootElement));
        var changed = await table.SaveAsync();
        Console.WriteLine($"[ethereum] changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>One row a day with the transactions of the day, from the chart's "chart_data" list. Today is left out: its count is not final.</summary>
    internal static IEnumerable<string[]> ChartRows(JsonElement chart, DateOnly today)
    {
        foreach (var point in chart.GetProperty("chart_data").EnumerateArray())
        {
            var date = DateOnly.Parse(point.GetProperty("date").GetString()!, CultureInfo.InvariantCulture);
            if (date >= today)
            {
                continue;
            }

            yield return [TableFile.Cell(date), TableFile.Cell(point.GetProperty("transactions_count").GetDecimal()), "", "", "", ""];
        }
    }

    /// <summary>The gas prices from the statistics and the base fee of the latest block, both in gwei, in the row of today.</summary>
    internal static string[] TodayRow(DateOnly today, JsonElement stats, JsonElement blocks)
    {
        var gas = stats.GetProperty("gas_prices");
        var latestBlock = blocks.GetProperty("items")[0];
        var baseFeeWei = decimal.Parse(latestBlock.GetProperty("base_fee_per_gas").GetString()!, CultureInfo.InvariantCulture);
        return
        [
            TableFile.Cell(today),
            "",
            TableFile.Cell(gas.GetProperty("slow").GetDecimal()),
            TableFile.Cell(gas.GetProperty("average").GetDecimal()),
            TableFile.Cell(gas.GetProperty("fast").GetDecimal()),
            TableFile.Cell(baseFeeWei / WeiPerGwei),
        ];
    }
}
