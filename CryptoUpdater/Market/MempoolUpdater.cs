using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The Bitcoin mempool and Lightning Network from mempool.space, one snapshot a day in network/BitcoinMempool.txt.gz. The
/// figures are read at the time of the run, so a later run of the same day replaces the row. Rows:
/// Date;FastestFeeSatVb;HalfHourFeeSatVb;HourFeeSatVb;EconomyFeeSatVb;MempoolTransactions;MempoolVsizeMvb;LightningNodes;LightningChannels;LightningCapacityBtc
/// </summary>
internal sealed class MempoolUpdater(HttpClient http)
{
    public const string Header = "Date;FastestFeeSatVb;HalfHourFeeSatVb;HourFeeSatVb;EconomyFeeSatVb;MempoolTransactions;MempoolVsizeMvb;LightningNodes;LightningChannels;LightningCapacityBtc";

    private const int Columns = 10;
    private const string FeesUrl = "https://mempool.space/api/v1/fees/recommended";
    private const string MempoolUrl = "https://mempool.space/api/mempool";
    private const string LightningUrl = "https://mempool.space/api/v1/lightning/statistics/latest";

    /// <summary>Returns true when the stored file changed. Throws when a source fails, so the stored file is kept.</summary>
    public async Task<bool> UpdateAsync(string path, DateOnly today)
    {
        using var fees = await MarketHttp.GetJsonAsync(http, FeesUrl);
        using var mempool = await MarketHttp.GetJsonAsync(http, MempoolUrl);
        using var lightning = await MarketHttp.GetJsonAsync(http, LightningUrl);

        var row = Row(today, fees.RootElement, mempool.RootElement, lightning.RootElement.GetProperty("latest"));
        var table = new TableFile(path, Header, keyColumns: 1, Columns);
        table.Load();
        table.Set(row);
        var changed = await table.SaveAsync();
        Console.WriteLine($"[mempool] {today:yyyy-MM-dd}, changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>The row of a day from the three responses. The mempool size is given in virtual bytes, so it is converted to megabytes; the Lightning capacity is in satoshis.</summary>
    internal static string[] Row(DateOnly today, JsonElement fees, JsonElement mempool, JsonElement lightning) =>
    [
        TableFile.Cell(today),
        TableFile.Cell(fees.GetProperty("fastestFee").GetDecimal()),
        TableFile.Cell(fees.GetProperty("halfHourFee").GetDecimal()),
        TableFile.Cell(fees.GetProperty("hourFee").GetDecimal()),
        TableFile.Cell(fees.GetProperty("economyFee").GetDecimal()),
        TableFile.Cell(mempool.GetProperty("count").GetDecimal()),
        TableFile.Cell(mempool.GetProperty("vsize").GetDecimal() / 1_000_000m),
        TableFile.Cell(lightning.GetProperty("node_count").GetDecimal()),
        TableFile.Cell(lightning.GetProperty("channel_count").GetDecimal()),
        TableFile.Cell(lightning.GetProperty("total_capacity").GetDecimal() / 100_000_000m),
    ];
}
