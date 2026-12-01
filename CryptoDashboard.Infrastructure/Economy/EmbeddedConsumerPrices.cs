using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;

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
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the consumer price file.</param>
    public EmbeddedConsumerPrices(Assembly resources)
    {
        _usCpi = new Lazy<ConsumerPriceHistory?>(() => Load(resources));
    }

    public ConsumerPriceHistory? UsCpi => _usCpi.Value;

    private static ConsumerPriceHistory? Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(FileName);
        if (stream is null)
        {
            return null;
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        // FRED series CPIAUCSL: consumer price index for all urban consumers, seasonally adjusted, monthly.
        return new ConsumerPriceHistory("CPIAUCSL", "US consumer price index", "index, 1982-1984 = 100", ConsumerPriceCsv.ReadPoints(reader));
    }
}
