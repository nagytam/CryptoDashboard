using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The consumer price index file embedded into this assembly at build time. The file is produced by the CryptoUpdater
/// console app.
/// </summary>
public sealed class EmbeddedConsumerPrices : IConsumerPriceHistory
{
    /// <summary>The embedded resource name, as set in the project file.</summary>
    public const string FileName = "USDCPI.txt.gz";

    private readonly Lazy<ConsumerPriceHistory?> _usCpi;

    public EmbeddedConsumerPrices()
    {
        _usCpi = new Lazy<ConsumerPriceHistory?>(() => Load());
    }

    public ConsumerPriceHistory? UsCpi => _usCpi.Value;

    private static ConsumerPriceHistory? Load()
    {
        using var reader = DataFeedStore.OpenText(FileName);
        if (reader is null)
        {
            return null;
        }
        // FRED series CPIAUCSL: consumer price index for all urban consumers, seasonally adjusted, monthly.
        return new ConsumerPriceHistory("CPIAUCSL", "US consumer price index", "index, 1982-1984 = 100", ConsumerPriceCsv.ReadPoints(reader));
    }
}
