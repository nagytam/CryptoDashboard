using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Mortgages;
using CryptoDashboard.Domain.Mortgages;

namespace CryptoDashboard.Infrastructure.Mortgages;

/// <summary>
/// The SARON mortgage rates embedded into this assembly at build time. CryptoUpdater writes them to
/// <c>mortgages/SaronMortgageOfferings.txt.gz</c>: a header <c>Provider;Product;RatePercent;AsOf</c>, then one offer per line.
/// </summary>
public sealed class EmbeddedSaronMortgageOfferings : ISaronMortgageOfferings
{
    /// <summary>The embedded resource name of the SARON offers file, as set in the project file.</summary>
    public const string OffersResource = "mortgages/SaronMortgageOfferings.txt.gz";

    private const int ColumnCount = 4;

    private readonly Lazy<SaronMortgageOfferings?> _offerings;

    public EmbeddedSaronMortgageOfferings()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the offers file.</param>
    public EmbeddedSaronMortgageOfferings(Assembly resources)
    {
        _offerings = new Lazy<SaronMortgageOfferings?>(() => Load(resources));
    }

    public SaronMortgageOfferings? For(string sourceName) =>
        string.Equals(sourceName, MortgageSources.Bonus.Name, StringComparison.Ordinal) ? _offerings.Value : null;

    private static SaronMortgageOfferings? Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(OffersResource);
        if (stream is null)
        {
            return null;
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return Parse(reader);
    }

    /// <summary>
    /// Reads the file. Rows that do not parse are skipped; the day is the one of the first valid row. A row with a
    /// rate that is not a number is skipped too.
    /// </summary>
    public static SaronMortgageOfferings? Parse(TextReader reader)
    {
        var offers = new List<SaronMortgageOffer>();
        DateOnly? asOf = null;
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(';');
            if (parts.Length != ColumnCount
                || parts[0].Length == 0
                || !decimal.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var rate)
                || !DateOnly.TryParseExact(parts[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            asOf ??= date;
            offers.Add(new SaronMortgageOffer(parts[0], parts[1], rate));
        }

        return asOf is null ? null : new SaronMortgageOfferings(MortgageSources.Bonus.Name, asOf.Value, offers);
    }
}
