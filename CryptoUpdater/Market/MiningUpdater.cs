using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The Bitcoin mining details from mempool.space, one snapshot a day:
/// <list type="bullet">
/// <item><description><c>mining/MiningPools.txt.gz</c>: the blocks each pool found in the last seven days. Rows: <c>Date;Pool;Blocks</c>.
/// A day's rows are replaced in full on each run, since the window moves.</description></item>
/// <item><description><c>mining/DifficultyAdjustment.txt.gz</c>: the difficulty adjustment in progress and the change the network expects at the next
/// retarget. Rows: <c>Date;ProgressPercent;EstimatedChangePercent;RemainingBlocks;EstimatedRetargetDate;PreviousChangePercent</c>.</description></item>
/// </list>
/// Both responses are read before either file is written, so a failure leaves both files as they were.
/// </summary>
internal sealed class MiningUpdater(HttpClient http)
{
    public const string PoolsHeader = "Date;Pool;Blocks";
    public const string DifficultyHeader = "Date;ProgressPercent;EstimatedChangePercent;RemainingBlocks;EstimatedRetargetDate;PreviousChangePercent";

    private const string PoolsUrl = "https://mempool.space/api/v1/mining/pools/1w";
    private const string DifficultyUrl = "https://mempool.space/api/v1/difficulty-adjustment";

    /// <summary>Returns whether any file changed.</summary>
    public async Task<bool> UpdateAsync(string poolsPath, string difficultyPath, DateOnly today)
    {
        using var pools = await MarketHttp.GetJsonAsync(http, PoolsUrl);
        using var difficulty = await MarketHttp.GetJsonAsync(http, DifficultyUrl);

        var poolRows = PoolRows(today, pools.RootElement);
        var difficultyRow = DifficultyRow(today, difficulty.RootElement);

        var poolTable = new TableFile(poolsPath, PoolsHeader, keyColumns: 2, columns: 3);
        poolTable.Load();
        poolTable.Remove(row => row[0] == TableFile.Cell(today));
        foreach (var row in poolRows)
        {
            poolTable.Set(row);
        }

        var difficultyTable = new TableFile(difficultyPath, DifficultyHeader, keyColumns: 1, columns: 6);
        difficultyTable.Load();
        difficultyTable.Set(difficultyRow);

        var poolsChanged = await poolTable.SaveAsync();
        var difficultyChanged = await difficultyTable.SaveAsync();
        Console.WriteLine($"[mining] {today:yyyy-MM-dd}, pools changed: {poolsChanged}, difficulty changed: {difficultyChanged}");
        return poolsChanged || difficultyChanged;
    }

    /// <summary>The rows of the pools of the window: one per pool with at least one block.</summary>
    internal static IReadOnlyList<string[]> PoolRows(DateOnly today, JsonElement response) =>
        response.GetProperty("pools").EnumerateArray()
            .Where(pool => pool.GetProperty("blockCount").GetInt32() > 0)
            .Select(pool => new[]
            {
                TableFile.Cell(today),
                TableFile.Cell(pool.GetProperty("name").GetString()),
                TableFile.Cell((decimal)pool.GetProperty("blockCount").GetInt32()),
            })
            .ToList();

    /// <summary>The row of the difficulty adjustment in progress. The retarget time is given in milliseconds since the Unix epoch.</summary>
    internal static string[] DifficultyRow(DateOnly today, JsonElement response) =>
    [
        TableFile.Cell(today),
        TableFile.Cell(response.GetProperty("progressPercent").GetDecimal()),
        TableFile.Cell(response.GetProperty("difficultyChange").GetDecimal()),
        TableFile.Cell((decimal)response.GetProperty("remainingBlocks").GetInt32()),
        TableFile.Cell(DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(response.GetProperty("estimatedRetargetDate").GetInt64()).UtcDateTime)),
        TableFile.Cell(response.GetProperty("previousRetarget").GetDecimal()),
    ];
}
