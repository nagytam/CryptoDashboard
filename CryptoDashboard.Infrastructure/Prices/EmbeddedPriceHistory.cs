using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices;

/// <summary>
/// The price history files embedded into this assembly at build time. The files are produced by the
/// CryptoUpdater console app.
/// </summary>
public sealed class EmbeddedPriceHistory : IPriceHistory
{
    private static readonly (string Symbol, string Name)[] CoinDefinitions =
    [
        ("BTCUSDT", "Bitcoin"),
        ("ETHUSDT", "Ethereum"),
        ("SOLUSDT", "Solana"),
        ("XRPUSDT", "XRP"),
        ("ADAUSDT", "Cardano"),
        ("DOGEUSDT", "Dogecoin"),
    ];

    private readonly Lazy<IReadOnlyList<CoinHistory>> _coins;
    private readonly Lazy<DateTime?> _lastUpdated;

    public EmbeddedPriceHistory()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the price files.</param>
    public EmbeddedPriceHistory(Assembly resources)
    {
        _coins = new Lazy<IReadOnlyList<CoinHistory>>(() => LoadAll(resources));
        _lastUpdated = new Lazy<DateTime?>(() => LoadLastUpdated(resources));
    }

    public IReadOnlyList<CoinHistory> Coins => _coins.Value;

    public DateTime? LastUpdatedUtc => _lastUpdated.Value;

    private static DateTime? LoadLastUpdated(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream("updated.txt");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return PriceHistoryCsv.ParseUpdatedUtc(reader.ReadLine());
    }

    private static IReadOnlyList<CoinHistory> LoadAll(Assembly assembly)
    {
        var result = new List<CoinHistory>();

        foreach (var (symbol, name) in CoinDefinitions)
        {
            using var stream = assembly.GetManifestResourceStream($"{symbol}.txt.gz");
            if (stream is null)
            {
                continue;
            }

            using var gzip = new GZipStream(stream, CompressionMode.Decompress);
            using var reader = new StreamReader(gzip);
            result.Add(new CoinHistory(symbol, name, PriceHistoryCsv.ReadCandles(reader)));
        }

        return result;
    }
}
