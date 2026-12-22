using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Prices;

/// <summary>
/// The price history files from the datafeed database. The files are produced by the CryptoUpdater
/// console app: one set per daily source. Yahoo Finance files sit at the root, the Binance files under the
/// "binance/" prefix.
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

    /// <summary>The file name prefix of each daily source's files in the datafeed database.</summary>
    private static readonly IReadOnlyDictionary<string, string> ResourcePrefixes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        [PriceSources.YahooFinance.Name] = string.Empty,
        [PriceSources.BinanceDaily.Name] = "binance/",
        [PriceSources.CoinbaseDaily.Name] = "coinbase/",
    };

    private readonly IReadOnlyDictionary<string, Lazy<IReadOnlyList<CoinHistory>>> _coinsBySource;
    private readonly Lazy<DateTime?> _lastUpdated;

    public EmbeddedPriceHistory()
    {
        _coinsBySource = ResourcePrefixes.ToDictionary(
            entry => entry.Key,
            entry => new Lazy<IReadOnlyList<CoinHistory>>(() => LoadAll(entry.Value)),
            StringComparer.Ordinal);
        _lastUpdated = new Lazy<DateTime?>(() => LoadLastUpdated());
    }

    public IReadOnlyList<CoinHistory> Coins => CoinsFrom(PriceSources.YahooFinance.Name);

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) =>
        _coinsBySource.TryGetValue(sourceName, out var coins) ? coins.Value : [];

    public DateTime? LastUpdatedUtc => _lastUpdated.Value;

    private static DateTime? LoadLastUpdated()
    {
        using var reader = DataFeedStore.OpenText("updated.txt");
        if (reader is null)
        {
            return null;
        }

        return PriceHistoryCsv.ParseUpdatedUtc(reader.ReadLine());
    }

    private static IReadOnlyList<CoinHistory> LoadAll(string resourcePrefix)
    {
        var result = new List<CoinHistory>();

        foreach (var (symbol, name) in CoinDefinitions)
        {
            using var reader = DataFeedStore.OpenText($"{resourcePrefix}{symbol}.txt.gz");
            if (reader is null)
            {
                continue;
            }

            result.Add(new CoinHistory(symbol, name, PriceHistoryCsv.ReadCandles(reader)));
        }

        return result;
    }
}
