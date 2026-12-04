using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace CryptoUpdater;

/// <summary>
/// Downloads the Säule 3a account rate comparison of VermögensZentrum and writes it as <c>Provider;RatePercent;AsOf</c>
/// rows to the pillar3a folder. The page has one table of providers; the day comes from the column heading.
/// </summary>
internal sealed partial class Pillar3aRatesUpdater(HttpClient http)
{
    private const string PageUrl = "https://www.vermoegenszentrum.ch/finanzrechner-und-vergleiche/saeule-3a-aktuelle-zinsen-im-vergleich";
    public const string FileName = "AccountRates.txt.gz";

    // The comparison lists about sixty providers. Fewer means the page layout changed, and the stored list is kept.
    private const int MinimumProviders = 20;

    /// <summary>Returns true when the stored rates changed.</summary>
    public async Task<bool> UpdateAsync(string directory)
    {
        var path = Path.Combine(directory, FileName);

        using var response = await http.GetAsync(PageUrl);
        response.EnsureSuccessStatusCode();
        var (asOf, offers) = Parse(await response.Content.ReadAsStringAsync());

        if (offers.Count < MinimumProviders)
        {
            throw new InvalidOperationException($"The Säule 3a page listed only {offers.Count} provider(s).");
        }

        var date = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var rows = new List<string> { "Provider;RatePercent;AsOf" };
        rows.AddRange(offers.Select(offer =>
            $"{offer.Provider};{offer.RatePercent.ToString(CultureInfo.InvariantCulture)};{date}"));

        var changed = true;
        if (File.Exists(path))
        {
            changed = !GzipFile.ReadLines(path).SequenceEqual(rows);
        }

        if (changed)
        {
            await GzipFile.WriteLinesAsync(path, rows);
        }

        Console.WriteLine($"[pillar3a] {offers.Count} provider(s) as of {date}, changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>Reads the day from the heading "Zinssatz am d.m.yyyy" and each provider row: a name, then a rate such as "0.650%".</summary>
    internal static (DateOnly AsOf, List<(string Provider, decimal RatePercent)> Offers) Parse(string html)
    {
        var heading = HeadingRegex().Match(html);
        if (!heading.Success
            || !DateOnly.TryParseExact(heading.Groups[1].Value, "d.M.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var asOf))
        {
            throw new InvalidOperationException("The Säule 3a page has no rate date.");
        }

        var offers = new List<(string, decimal)>();
        foreach (var row in RowRegex().Matches(html).Select(match => match.Groups[1].Value))
        {
            var cells = CellRegex().Matches(row).Select(match => match.Groups[1].Value).ToList();
            if (cells.Count < 2)
            {
                continue;
            }

            var provider = Clean(cells[0]);
            var rate = Clean(cells[1]);
            var percent = RateRegex().Match(rate);
            if (provider.Length == 0 || provider.Contains(';') || !percent.Success
                || !decimal.TryParse(percent.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                continue;
            }

            offers.Add((provider, value));
        }

        return (asOf, offers);
    }

    private static string Clean(string cell) =>
        WebUtility.HtmlDecode(TagRegex().Replace(cell, " ")).Trim();

    [GeneratedRegex(@"Zinssatz am (\d{1,2}\.\d{1,2}\.\d{4})")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex RowRegex();

    [GeneratedRegex(@"<td[^>]*>(.*?)</td>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex CellRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"^(\d+(?:\.\d+)?)%$")]
    private static partial Regex RateRegex();
}
