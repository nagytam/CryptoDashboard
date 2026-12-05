using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The value locked in DeFi on each tracked blockchain, from DefiLlama, in chains/ChainTvl.txt.gz: one row per chain and day, the
/// whole history on every run. Today is left out, since its value is not final. Rows: Date;Chain;Tvl
/// </summary>
internal sealed class ChainTvlUpdater(HttpClient http)
{
    public const string Header = "Date;Chain;Tvl";

    private const int Columns = 3;
    private const string HistoryUrl = "https://api.llama.fi/v2/historicalChainTvl/";

    /// <summary>The chains, by their DefiLlama name.</summary>
    public static readonly string[] Chains =
        ["Ethereum", "Solana", "BSC", "Tron", "Bitcoin", "Base", "Arbitrum", "Avalanche", "Polygon", "Sui", "Ton"];

    /// <summary>Returns whether the file changed, and how many chains failed. A failed chain keeps its stored rows.</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(string path, DateOnly today)
    {
        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        var failures = 0;
        foreach (var chain in Chains)
        {
            try
            {
                using var history = await MarketHttp.GetJsonAsync(http, HistoryUrl + Uri.EscapeDataString(chain));
                foreach (var row in Rows(chain, history.RootElement, today))
                {
                    table.Merge(row);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"[chains] {chain} failed: {ex.Message}");
                failures++;
            }
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[chains] changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>The rows of a chain's history: one a day, from the UTC day of each point. Days with no value, and today, are skipped.</summary>
    internal static IEnumerable<string[]> Rows(string chain, JsonElement history, DateOnly today)
    {
        foreach (var point in history.EnumerateArray())
        {
            var date = MarketHttp.DayOf(point.GetProperty("date").GetInt64());
            var tvl = point.GetProperty("tvl").GetDecimal();
            if (date >= today || tvl <= 0m)
            {
                continue;
            }

            yield return [TableFile.Cell(date), TableFile.Cell(chain), TableFile.Cell(tvl)];
        }
    }
}
