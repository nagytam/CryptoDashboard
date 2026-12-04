using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Mortgages;
using CryptoDashboard.Domain.Mortgages;

namespace CryptoDashboard.Infrastructure.Mortgages;

/// <summary>
/// The mortgage rates embedded into this assembly at build time. CryptoUpdater writes them to
/// <c>mortgages/MortgageOfferings.txt.gz</c>: a header <c>Provider;Fixed1Y;...;Fixed15Y;Variable;AsOf</c>, then one
/// provider per line. An empty rate cell means the provider does not offer that term.
/// </summary>
public sealed class EmbeddedMortgageOfferings : IMortgageOfferings
{
    /// <summary>The embedded resource name of the offerings file, as set in the project file.</summary>
    public const string OfferingsResource = "mortgages/MortgageOfferings.txt.gz";

    // Provider, one column per fixed term, the variable rate and the day.
    private const int ColumnCount = 1 + 15 + 1 + 1;

    private readonly Lazy<MortgageOfferings?> _offerings;

    public EmbeddedMortgageOfferings()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the offerings file.</param>
    public EmbeddedMortgageOfferings(Assembly resources)
    {
        _offerings = new Lazy<MortgageOfferings?>(() => Load(resources));
    }

    public MortgageOfferings? For(string sourceName) =>
        string.Equals(sourceName, MortgageSources.VermogensZentrum.Name, StringComparison.Ordinal) ? _offerings.Value : null;

    private static MortgageOfferings? Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(OfferingsResource);
        if (stream is null)
        {
            return null;
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return Parse(reader);
    }

    /// <summary>
    /// Reads the file. Rows that do not parse are skipped; the day is the one of the first valid row. A provider with
    /// no rate at all is skipped too.
    /// </summary>
    public static MortgageOfferings? Parse(TextReader reader)
    {
        var offers = new List<MortgageOffer>();
        DateOnly? asOf = null;
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(';');
            if (parts.Length != ColumnCount
                || parts[0].Length == 0
                || !DateOnly.TryParseExact(parts[^1], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            var fixedRates = new Dictionary<int, decimal>();
            for (var index = 0; index < MortgageTerms.FixedYears.Count; index++)
            {
                if (TryRate(parts[1 + index], out var rate))
                {
                    fixedRates[MortgageTerms.FixedYears[index]] = rate;
                }
            }

            var variable = TryRate(parts[^2], out var variableRate) ? variableRate : (decimal?)null;
            if (fixedRates.Count == 0 && variable is null)
            {
                continue;
            }

            asOf ??= date;
            offers.Add(new MortgageOffer(parts[0], fixedRates, variable));
        }

        return asOf is null ? null : new MortgageOfferings(MortgageSources.VermogensZentrum.Name, asOf.Value, offers);
    }

    private static bool TryRate(string cell, out decimal rate) =>
        decimal.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out rate);
}
