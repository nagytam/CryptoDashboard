using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace CryptoUpdater;

/// <summary>
/// Downloads the SARON mortgage rates that bonus.ch lists and writes them to the mortgages folder as
/// <c>Provider;Product;RatePercent;AsOf</c> rows. The page lists the ten best SARON rates in a section with the heading
/// "Die besten 10 SARON-Hypothekarzinssätze", and dates the list with "Stand dd.mm.yyyy".
/// </summary>
internal sealed partial class SaronMortgageOfferingsUpdater(HttpClient http)
{
    private const string PageUrl = "https://www.bonus.ch/Hypothek/Listen-Hypothekenzinsen-Vergleich-Zinssaetze.aspx";
    public const string FileName = "SaronMortgageOfferings.txt.gz";

    // The page lists ten offers. Fewer means the page layout changed, and the stored list is kept.
    private const int MinimumOffers = 5;

    /// <summary>Returns true when the stored rates changed.</summary>
    public async Task<bool> UpdateAsync(string directory)
    {
        var path = Path.Combine(directory, FileName);

        using var response = await http.GetAsync(PageUrl);
        response.EnsureSuccessStatusCode();
        var (asOf, offers) = Parse(await response.Content.ReadAsStringAsync());

        if (offers.Count < MinimumOffers)
        {
            throw new InvalidOperationException($"The SARON section listed only {offers.Count} offer(s).");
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

        Console.WriteLine($"[saron] {offers.Count} offer(s) as of {asOf:yyyy-MM-dd}, changed: {changed} -> {path}");
        return changed;
    }

    /// <summary>The file lines: the header, then one row per offer with the day.</summary>
    internal static List<string> ToLines(DateOnly asOf, IReadOnlyList<SaronOffer> offers)
    {
        var date = asOf.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var lines = new List<string> { "Provider;Product;RatePercent;AsOf" };
        foreach (var offer in offers)
        {
            lines.Add(string.Join(';', offer.Provider, offer.Product, offer.RatePercent.ToString(CultureInfo.InvariantCulture), date));
        }

        return lines;
    }

    /// <summary>
    /// Reads the day and the SARON offers from the page text. A name such as "Migros Bank / SARON" gives the provider
    /// before the slash and the product after it; a name such as "GLKB Rollover" gives the provider and the last word.
    /// </summary>
    internal static (DateOnly AsOf, List<SaronOffer> Offers) Parse(string html)
    {
        var text = Text(html);

        var stamp = StampRegex().Match(text);
        if (!stamp.Success
            || !DateOnly.TryParseExact(stamp.Groups[1].Value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var asOf))
        {
            throw new InvalidOperationException("The SARON page has no rate date.");
        }

        var section = SectionRegex().Match(text);
        if (!section.Success)
        {
            throw new InvalidOperationException("The SARON page has no SARON section.");
        }

        // The section starts with the tab label "SARON", which is not part of the first offer's name.
        var body = section.Groups[1].Value.Trim();
        if (body.StartsWith("SARON ", StringComparison.Ordinal))
        {
            body = body[6..];
        }

        var offers = new List<SaronOffer>();
        foreach (var groups in OfferRegex().Matches(body).Select(item => item.Groups))
        {
            var name = groups[1].Value.Trim();
            var rate = decimal.Parse(groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
            var (provider, product) = Split(name);
            offers.Add(new SaronOffer(provider, product, rate));
        }

        return (asOf, offers);
    }

    private static (string Provider, string Product) Split(string name)
    {
        var slash = name.IndexOf(" / ", StringComparison.Ordinal);
        if (slash >= 0)
        {
            return (name[..slash].Trim(), name[(slash + 3)..].Trim());
        }

        var space = name.LastIndexOf(' ');
        return space > 0
            ? (name[..space].Trim(), name[(space + 1)..])
            : (name, string.Empty);
    }

    /// <summary>The visible text of the page: scripts and styles removed, tags dropped, entities decoded, spaces collapsed.</summary>
    private static string Text(string html)
    {
        var withoutCode = ScriptOrStyleRegex().Replace(html, " ");
        var withoutTags = TagRegex().Replace(withoutCode, " ");
        return WebUtility.HtmlDecode(WhitespaceRegex().Replace(withoutTags, " ")).Trim();
    }

    /// <summary>One offer: the name, then its rate such as "0.900 %".</summary>
    internal sealed record SaronOffer(string Provider, string Product, decimal RatePercent);

    [GeneratedRegex(@"Die besten 10 SARON-Hypothekarzinssätze(.*?)Persönlichen Hypothekenvergleich", RegexOptions.Singleline)]
    private static partial Regex SectionRegex();

    [GeneratedRegex(@"([^%]+?)\s(\d+(?:\.\d+)?)\s*%")]
    private static partial Regex OfferRegex();

    [GeneratedRegex(@"Stand\s+(\d{2}\.\d{2}\.\d{4})")]
    private static partial Regex StampRegex();

    [GeneratedRegex(@"<(script|style)[^>]*>.*?</\1>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex ScriptOrStyleRegex();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
