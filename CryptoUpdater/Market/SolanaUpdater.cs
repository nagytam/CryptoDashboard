using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The Solana network from its public RPC node, in network/Solana.txt.gz: one row per day, written from the node's figures at the
/// time of the run, so a later run of the same day replaces the row. Rows:
/// Date;Epoch;Slot;Transactions;TransactionsPerSecond;SupplySol;CirculatingSol;Validators
/// </summary>
internal sealed class SolanaUpdater(HttpClient http)
{
    public const string Header = "Date;Epoch;Slot;Transactions;TransactionsPerSecond;SupplySol;CirculatingSol;Validators";

    private const int Columns = 8;
    private const string RpcUrl = "https://api.mainnet-beta.solana.com";

    // About an hour of samples: the rate is the transactions over the time they cover.
    private const int PerformanceSamples = 60;
    private const decimal LamportsPerSol = 1_000_000_000m;

    /// <summary>Returns true when the stored file changed. Throws when the node does not answer, so the stored file is kept.</summary>
    public async Task<bool> UpdateAsync(string path, DateOnly today)
    {
        using var epoch = await Rpc("getEpochInfo", "[]");
        using var samples = await Rpc("getRecentPerformanceSamples", $"[{PerformanceSamples}]");
        using var supply = await Rpc("getSupply", "[{\"excludeNonCirculatingAccountsList\":true}]");
        using var votes = await Rpc("getVoteAccounts", "[]");

        var table = new TableFile(path, Header, keyColumns: 1, Columns);
        table.Load();
        table.Set(Row(today, epoch.RootElement.GetProperty("result"), samples.RootElement.GetProperty("result"),
            supply.RootElement.GetProperty("result").GetProperty("value"), votes.RootElement.GetProperty("result")));
        var changed = await table.SaveAsync();
        Console.WriteLine($"[solana] {today:yyyy-MM-dd}, changed: {changed} -> {path}");
        return changed;
    }

    // A JSON-RPC call. The reply is a document with a "result" property; an "error" property fails the call.
    private async Task<JsonDocument> Rpc(string method, string parameters)
    {
        var document = await MarketHttp.PostJsonAsync(
            http, RpcUrl,
            $"{{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"{method}\",\"params\":{parameters}}}");
        if (document.RootElement.TryGetProperty("error", out var error))
        {
            document.Dispose();
            throw new InvalidOperationException($"{method} failed: {error}");
        }

        return document;
    }

    /// <summary>The row of a day. The transactions are the count since genesis, without votes; the rate is over the samples.</summary>
    internal static string[] Row(DateOnly today, JsonElement epoch, JsonElement samples, JsonElement supply, JsonElement votes)
    {
        decimal transactions = 0m, seconds = 0m;
        foreach (var sample in samples.EnumerateArray())
        {
            transactions += sample.GetProperty("numNonVoteTransactions").GetDecimal();
            seconds += sample.GetProperty("samplePeriodSecs").GetDecimal();
        }

        var validators = votes.GetProperty("current").GetArrayLength() + votes.GetProperty("delinquent").GetArrayLength();
        return
        [
            TableFile.Cell(today),
            TableFile.Cell(epoch.GetProperty("epoch").GetDecimal()),
            TableFile.Cell(epoch.GetProperty("absoluteSlot").GetDecimal()),
            TableFile.Cell(epoch.GetProperty("transactionCount").GetDecimal()),
            TableFile.Cell(seconds > 0m ? Math.Round(transactions / seconds, 2, MidpointRounding.AwayFromZero) : 0m),
            TableFile.Cell(supply.GetProperty("total").GetDecimal() / LamportsPerSol),
            TableFile.Cell(supply.GetProperty("circulating").GetDecimal() / LamportsPerSol),
            TableFile.Cell(validators.ToString(CultureInfo.InvariantCulture)),
        ];
    }
}
