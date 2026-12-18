using System.Globalization;
using System.Text.Json;
using CryptoUpdater.Market;

namespace CryptoUpdater.Quantum;

/// <summary>
/// Keeps quantum/QuantumReadiness.txt.gz up to date: one row per coin of <see cref="QuantumReadinessCatalog"/>, written on every run.
/// The stage, the problems, the solutions and the timeline come from the catalog; the market capitalization and its rank come from
/// CoinGecko. When CoinGecko does not answer, the failure is logged and counted, and the stored market figures are kept.
/// The file is written only when its content changed. Lists are separated by " | ".
/// </summary>
internal sealed class QuantumReadinessUpdater(string path, HttpClient http)
{
    public const string Header = "Date;ReviewedOn;Symbol;Name;Stage;Signatures;Problems;Solutions;Timeline;Sources;MarketCapUsd;MarketCapRank";

    private const int Columns = 12;
    private const string MarketsUrl = "https://api.coingecko.com/api/v3/coins/markets?vs_currency=usd&sparkline=false&ids=";
    private const string ListSeparator = " | ";

    /// <summary>Returns whether the file changed, and the number of failed sources (CoinGecko).</summary>
    public async Task<(bool Changed, int Failures)> UpdateAsync(DateOnly today)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var stored = StoredMarket();
        var failures = 0;
        var fresh = new Dictionary<string, CoinMarket>(StringComparer.Ordinal);
        try
        {
            var ids = string.Join(',', SupplyUpdater.CoinGeckoIds.Values);
            using var markets = await MarketHttp.GetJsonAsync(http, MarketsUrl + ids);
            fresh = MarketFigures(markets.RootElement);
        }
        catch (Exception ex)
        {
            failures++;
            Console.Error.WriteLine($"[quantum] market figures failed, the stored ones are kept: {ex.Message}");
        }

        var rows = QuantumReadinessCatalog.Coins
            .Select(coin => Row(coin, today, fresh.GetValueOrDefault(coin.Symbol) is { } figures
                ? figures
                : stored.GetValueOrDefault(coin.Symbol) ?? new CoinMarket(null, null)))
            .Select(cells => string.Join(';', cells))
            .ToList();

        var changed = await TableFile.WriteIfChangedAsync(path, Header, rows);
        Console.WriteLine($"[quantum] {rows.Count} coin(s), changed: {changed} -> {path}");
        return (changed, failures);
    }

    /// <summary>The cells of one coin's row. The market figures are empty when neither CoinGecko nor the stored file has them.</summary>
    internal static string[] Row(QuantumAssessment coin, DateOnly today, CoinMarket market) =>
    [
        TableFile.Cell(today),
        TableFile.Cell(QuantumReadinessCatalog.Reviewed),
        coin.Symbol,
        TableFile.Cell(coin.Name),
        coin.Stage.ToString(),
        TableFile.Cell(coin.Signatures),
        TableFile.Cell(string.Join(ListSeparator, coin.Problems)),
        TableFile.Cell(string.Join(ListSeparator, coin.Solutions)),
        TableFile.Cell(coin.Timeline),
        TableFile.Cell(string.Join(ListSeparator, coin.Sources)),
        TableFile.Cell(market.MarketCapUsd),
        market.Rank is { } rank ? rank.ToString(CultureInfo.InvariantCulture) : string.Empty,
    ];

    /// <summary>The market capitalization and rank of each coin CoinGecko returned, by symbol.</summary>
    internal static Dictionary<string, CoinMarket> MarketFigures(JsonElement markets)
    {
        var result = new Dictionary<string, CoinMarket>(StringComparer.Ordinal);
        foreach (var item in markets.EnumerateArray())
        {
            var id = item.GetProperty("id").GetString();
            var symbol = SupplyUpdater.CoinGeckoIds.FirstOrDefault(pair => pair.Value == id).Key;
            if (symbol is null)
            {
                continue;
            }

            var cap = item.TryGetProperty("market_cap", out var capValue) && capValue.ValueKind == JsonValueKind.Number ? capValue.GetDecimal() : (decimal?)null;
            var rank = item.TryGetProperty("market_cap_rank", out var rankValue) && rankValue.ValueKind == JsonValueKind.Number ? rankValue.GetInt32() : (int?)null;
            result[symbol] = new CoinMarket(cap, rank);
        }

        return result;
    }

    // The market figures in the stored file, by symbol, so that a failed run keeps them.
    private Dictionary<string, CoinMarket> StoredMarket()
    {
        var result = new Dictionary<string, CoinMarket>(StringComparer.Ordinal);
        if (!File.Exists(path))
        {
            return result;
        }

        foreach (var cells in GzipFile.ReadLines(path).Skip(1).Select(line => line.Split(';')).Where(cells => cells.Length == Columns))
        {
            result[cells[2]] = new CoinMarket(
                decimal.TryParse(cells[10], NumberStyles.Float, CultureInfo.InvariantCulture, out var cap) ? cap : null,
                int.TryParse(cells[11], NumberStyles.Integer, CultureInfo.InvariantCulture, out var rank) ? rank : null);
        }

        return result;
    }
}

/// <summary>A coin's market capitalization in US dollars and its rank, either of which can be unknown.</summary>
internal sealed record CoinMarket(decimal? MarketCapUsd, int? Rank);
