using System.Globalization;
using CryptoDashboard.Application.Pillar3a;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Pillar3a;

/// <summary>
/// The Säule 3a account rates embedded into this assembly at build time. CryptoUpdater writes them to
/// <c>pillar3a/AccountRates.txt.gz</c>: a header <c>Provider;RatePercent;AsOf</c>, then one provider per line.
/// </summary>
public sealed class EmbeddedPillar3aAccounts : IPillar3aAccounts
{
    /// <summary>The embedded resource name of the rates file, as set in the project file.</summary>
    public const string RatesResource = "pillar3a/AccountRates.txt.gz";

    private readonly Lazy<Pillar3aAccountRates?> _rates;

    public EmbeddedPillar3aAccounts()
    {
        _rates = new Lazy<Pillar3aAccountRates?>(() => Load());
    }

    public Pillar3aAccountRates? For(string sourceName) =>
        string.Equals(sourceName, Pillar3aSources.VermogensZentrum.Name, StringComparison.Ordinal) ? _rates.Value : null;

    private static Pillar3aAccountRates? Load()
    {
        using var reader = DataFeedStore.OpenText(RatesResource);
        if (reader is null)
        {
            return null;
        }
        return Parse(reader);
    }

    /// <summary>Reads the file. Rows that do not parse are skipped; the day is the one of the first valid row.</summary>
    public static Pillar3aAccountRates? Parse(TextReader reader)
    {
        var offers = new List<Pillar3aAccountOffer>();
        DateOnly? asOf = null;
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(';');
            if (parts.Length != 3
                || !decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var rate)
                || !DateOnly.TryParseExact(parts[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                continue;
            }

            asOf ??= date;
            offers.Add(new Pillar3aAccountOffer(parts[0], rate));
        }

        return asOf is null ? null : new Pillar3aAccountRates(Pillar3aSources.VermogensZentrum.Name, asOf.Value, offers);
    }
}
