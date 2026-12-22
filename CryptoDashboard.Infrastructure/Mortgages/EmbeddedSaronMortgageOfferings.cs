using System.Globalization;
using CryptoDashboard.Application.Mortgages;
using CryptoDashboard.Domain.Mortgages;
using CryptoDashboard.Infrastructure.Common;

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
    {
        _offerings = new Lazy<SaronMortgageOfferings?>(() => Load());
    }

    public SaronMortgageOfferings? For(string sourceName) =>
        string.Equals(sourceName, MortgageSources.Bonus.Name, StringComparison.Ordinal) ? _offerings.Value : null;

    private static SaronMortgageOfferings? Load()
    {
        using var reader = DataFeedStore.OpenText(OffersResource);
        if (reader is null)
        {
            return null;
        }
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
