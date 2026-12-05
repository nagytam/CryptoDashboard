using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The circulating, total and maximum supply of each coin from CoinGecko, one row per coin and day in supply/CoinSupply.txt.gz.
/// A coin with no fixed cap has an empty maximum. Rows: Date;Symbol;CirculatingSupply;TotalSupply;MaxSupply
/// </summary>
internal sealed class SupplyUpdater(HttpClient http)
{
    public const string Header = "Date;Symbol;CirculatingSupply;TotalSupply;MaxSupply";

    private const int Columns = 5;
    private const string MarketsUrl = "https://api.coingecko.com/api/v3/coins/markets?vs_currency=usd&sparkline=false&ids=";

    /// <summary>The CoinGecko id of each trading-pair symbol the dashboard follows.</summary>
    internal static readonly IReadOnlyDictionary<string, string> CoinGeckoIds = new Dictionary<string, string>
    {
        ["BTCUSDT"] = "bitcoin",
        ["BCHUSDT"] = "bitcoin-cash",
        ["ETHUSDT"] = "ethereum",
        ["XRPUSDT"] = "ripple",
        ["SOLUSDT"] = "solana",
        ["ADAUSDT"] = "cardano",
        ["DOGEUSDT"] = "dogecoin",
        ["DOTUSDT"] = "polkadot",
        ["LTCUSDT"] = "litecoin",
        ["TRXUSDT"] = "tron",
    };

    /// <summary>Returns true when the stored file changed. Throws when CoinGecko does not answer, so the stored file is kept. A coin CoinGecko does not return is left out of the day.</summary>
    public async Task<bool> UpdateAsync(string path, DateOnly today)
    {
        var ids = string.Join(',', CoinGeckoIds.Values);
        using var markets = await MarketHttp.GetJsonAsync(http, MarketsUrl + ids);
        var rows = Rows(today, markets.RootElement).ToList();
        if (rows.Count == 0)
        {
            throw new InvalidOperationException("CoinGecko returned no supply figures.");
        }

        var table = new TableFile(path, Header, keyColumns: 2, Columns);
        table.Load();
        foreach (var row in rows)
        {
            table.Set(row);
        }

        var changed = await table.SaveAsync();
        Console.WriteLine($"[supply] {rows.Count} coin(s), changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>One row per coin of the list that CoinGecko returned, with its supply figures. The supply is in coins.</summary>
    internal static IEnumerable<string[]> Rows(DateOnly today, JsonElement markets)
    {
        foreach (var market in markets.EnumerateArray())
        {
            var id = market.GetProperty("id").GetString();
            var symbol = CoinGeckoIds.FirstOrDefault(pair => pair.Value == id).Key;
            if (symbol is null)
            {
                continue;
            }

            yield return
            [
                TableFile.Cell(today),
                symbol,
                TableFile.Cell(Number(market, "circulating_supply")),
                TableFile.Cell(Number(market, "total_supply")),
                TableFile.Cell(Number(market, "max_supply")),
            ];
        }
    }

    private static decimal? Number(JsonElement market, string property) =>
        market.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : null;
}
