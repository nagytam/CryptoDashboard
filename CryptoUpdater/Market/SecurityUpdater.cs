using System.Globalization;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// The known hacks and exploits from DefiLlama's list, the whole list on every run, newest first, in security/Hacks.txt.gz.
/// Rows: Date;Name;Classification;Technique;AmountUsd;Chains;ReturnedUsd, with the chains separated by commas. An unknown
/// amount or returned amount is an empty cell.
/// </summary>
internal sealed class SecurityUpdater(HttpClient http)
{
    public const string Header = "Date;Name;Classification;Technique;AmountUsd;Chains;ReturnedUsd";

    private const string Url = "https://api.llama.fi/hacks";

    /// <summary>Returns true when the stored file changed. Throws when the source has no incidents, so the stored file is kept.</summary>
    public async Task<bool> UpdateAsync(string path)
    {
        using var hacks = await MarketHttp.GetJsonAsync(http, Url);
        var rows = Rows(hacks.RootElement).ToList();
        if (rows.Count == 0)
        {
            throw new InvalidOperationException("DefiLlama returned no hacks.");
        }

        var changed = await TableFile.WriteIfChangedAsync(path, Header, rows.Select(row => string.Join(';', row)));
        Console.WriteLine($"[security] {rows.Count} incident(s), changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>One row per incident, newest first. The source's date is a Unix time in seconds.</summary>
    internal static List<string[]> Rows(JsonElement hacks)
    {
        var rows = new List<(long Time, string[] Cells)>();
        foreach (var hack in hacks.EnumerateArray())
        {
            var time = hack.GetProperty("date").GetInt64();
            var chains = hack.TryGetProperty("chain", out var chain) && chain.ValueKind == JsonValueKind.Array
                ? string.Join(',', chain.EnumerateArray().Select(name => TableFile.Cell(name.GetString())))
                : string.Empty;
            rows.Add((time,
            [
                TableFile.Cell(MarketHttp.DayOf(time)),
                TableFile.Cell(Text(hack, "name")),
                TableFile.Cell(Text(hack, "classification")),
                TableFile.Cell(Text(hack, "technique")),
                TableFile.Cell(Number(hack, "amount")),
                chains,
                TableFile.Cell(Number(hack, "returnedFunds")),
            ]));
        }

        return rows
            .OrderByDescending(row => row.Time)
            .ThenBy(row => row.Cells[1], StringComparer.Ordinal)
            .Select(row => row.Cells)
            .ToList();
    }

    private static string? Text(JsonElement hack, string property) =>
        hack.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static decimal? Number(JsonElement hack, string property) =>
        hack.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : null;
}
