using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Infrastructure.Prices;

/// <summary>
/// The price history files embedded into this assembly at build time. The files are produced by the
/// CryptoUpdater console app: one set per daily source. Yahoo Finance files sit at the root of the
/// embedded resources, the Binance files under the "binance/" prefix.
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
        ("BCHUSDT", "Bitcoin Cash"),
        ("DOTUSDT", "Polkadot"),
        ("TRXUSDT", "TRON"),
        ("LTCUSDT", "Litecoin"),
    ];

    /// <summary>The embedded resource prefix of each daily source's files.</summary>
    private static readonly IReadOnlyDictionary<string, string> ResourcePrefixes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [PriceSources.YahooFinance.Name] = string.Empty,
        [PriceSources.BinanceDaily.Name] = "binance/",
        [PriceSources.CoinbaseDaily.Name] = "coinbase/",
    };

    private readonly IReadOnlyDictionary<string, Lazy<IReadOnlyList<CoinHistory>>> _coinsBySource;
    private readonly Lazy<DateTime?> _lastUpdated;

    public EmbeddedPriceHistory()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the price files.</param>
    public EmbeddedPriceHistory(Assembly resources)
    {
        _coinsBySource = ResourcePrefixes.ToDictionary(
            entry => entry.Key,
            entry => new Lazy<IReadOnlyList<CoinHistory>>(() => LoadAll(resources, entry.Value)),
            StringComparer.Ordinal);
        _lastUpdated = new Lazy<DateTime?>(() => LoadLastUpdated(resources));
    }

    public IReadOnlyList<CoinHistory> Coins => CoinsFrom(PriceSources.YahooFinance.Name);

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) =>
        _coinsBySource.TryGetValue(sourceName, out var coins) ? coins.Value : [];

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

    private static IReadOnlyList<CoinHistory> LoadAll(Assembly assembly, string resourcePrefix)
    {
        var result = new List<CoinHistory>();

        foreach (var (symbol, name) in CoinDefinitions)
        {
            using var stream = assembly.GetManifestResourceStream($"{resourcePrefix}{symbol}.txt.gz");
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
