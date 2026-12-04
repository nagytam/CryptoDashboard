using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CryptoUpdater;

/// <summary>
/// Downloads the mortgage rate comparison of VermögensZentrum and writes it to the mortgages folder as
/// <c>Provider;Fixed1Y;...;Fixed15Y;Variable;AsOf</c> rows, one per provider. The page renders its table from a JSON
/// settings block, which holds the day as <c>last_updated</c>. Each rate is a text such as "2.10%"; a missing rate is an empty cell.
/// </summary>
internal sealed partial class MortgageOfferingsUpdater(HttpClient http)
{
    private const string PageUrl = "https://www.vermoegenszentrum.ch/finanzrechner-und-vergleiche/aktuelle-hypothekarzinsen-im-vergleich";
    public const string FileName = "MortgageOfferings.txt.gz";

    // The comparison lists about thirty providers. Fewer means the page layout changed, and the stored list is kept.
    private const int MinimumProviders = 10;

    private const int MaximumFixedYears = 15;

    /// <summary>Returns true when the stored rates changed.</summary>
    public async Task<bool> UpdateAsync(string directory)
    {
        var path = Path.Combine(directory, FileName);

        using var response = await http.GetAsync(PageUrl);
        response.EnsureSuccessStatusCode();
        var (asOf, offers) = Parse(await response.Content.ReadAsStringAsync());

        if (offers.Count < MinimumProviders)
        {
            throw new InvalidOperationException($"The mortgage page listed only {offers.Count} provider(s).");
        }

        var rows = ToLines(asOf, offers);
        var changed = true;
        if (File.Exists(path))
        {
            changed = !GzipFile.ReadLines(path).SequenceEqual(rows);
        }

        if (changed)
        {
            await GzipFile.WriteLinesAsync(path, rows);
        }

        Console.WriteLine($"[mortgages] {offers.Count} provider(s) as of {asOf:yyyy-MM-dd}, changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>The file lines: the header, then one row per provider with its rates and the day.</summary>
    internal static List<string> ToLines(DateOnly asOf, IReadOnlyList<OfferRow> offers)
    {
        var header = "Provider;" + string.Join(';', Enumerable.Range(1, MaximumFixedYears).Select(year => $"Fixed{year}Y")) + ";Variable;AsOf";
        var date = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var lines = new List<string> { header };
        foreach (var offer in offers)
        {
            var cells = new List<string> { offer.Provider };
            cells.AddRange(offer.FixedPercent.Select(Cell));
            cells.Add(Cell(offer.VariablePercent));
            cells.Add(date);
            lines.Add(string.Join(';', cells));
        }

        return lines;
    }

    /// <summary>Reads the day and each provider's fixed rates for the terms 1 to 15 years and its variable rate.</summary>
    internal static (DateOnly AsOf, List<OfferRow> Offers) Parse(string html)
    {
        var block = SettingsBlockRegex().Match(html);
        if (!block.Success)
        {
            throw new InvalidOperationException("The mortgage page has no settings block.");
        }

        using var document = JsonDocument.Parse(block.Groups[1].Value);
        if (!document.RootElement.TryGetProperty("reMortgageRatesTable", out var table)
            || !table.TryGetProperty("data", out var data)
            || !data.TryGetProperty("rows", out var rows)
            || rows.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException("The mortgage page has no rate table.");
        }

        var lastUpdated = data.TryGetProperty("last_updated", out var stamp) ? stamp.GetString() : null;
        if (lastUpdated is null || lastUpdated.Length < 10
            || !DateOnly.TryParseExact(lastUpdated[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var asOf))
        {
            throw new InvalidOperationException("The mortgage page has no rate date.");
        }

        var offers = new List<OfferRow>();
        foreach (var row in rows.EnumerateArray())
        {
            var provider = row.TryGetProperty("provider", out var name) ? name.GetString()?.Trim() ?? string.Empty : string.Empty;
            if (provider.Length == 0 || provider.Contains(';') || !row.TryGetProperty("columns", out var columns))
            {
                continue;
            }

            var fixedRates = Enumerable.Range(1, MaximumFixedYears)
                .Select(year => Rate(columns, $"fixed{year}Years"))
                .ToList();
            var variable = Rate(columns, "variableRate");
            if (fixedRates.All(rate => rate is null) && variable is null)
            {
                continue;
            }

            offers.Add(new OfferRow(provider, fixedRates, variable));
        }

        return (asOf, offers);
    }

    /// <summary>The rate of one column, read from its text such as "2.10%". Null when the cell has no rate.</summary>
    private static decimal? Rate(JsonElement columns, string column)
    {
        if (!columns.TryGetProperty(column, out var cell)
            || !cell.TryGetProperty("string", out var text)
            || text.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var match = RateRegex().Match(text.GetString()!);
        return match.Success && decimal.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }

    private static string Cell(decimal? value) =>
        value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>One provider's rates: the fixed rate for each term 1 to 15 years (null when not offered), and the variable rate.</summary>
    internal sealed record OfferRow(string Provider, IReadOnlyList<decimal?> FixedPercent, decimal? VariablePercent);

    [GeneratedRegex("<script type=\"application/json\" data-drupal-selector=\"drupal-settings-json\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex SettingsBlockRegex();

    [GeneratedRegex(@"^(\d+(?:\.\d+)?)%$")]
    private static partial Regex RateRegex();
}
