using System.Reflection;
using CryptoDashboard.Models;

namespace CryptoDashboard.Services;

/// <summary>
/// Reads the price history files that are embedded into the application at build time.
/// The files are produced by the CryptoUpdater console app.
/// </summary>
public sealed class PriceHistoryService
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

    private readonly Lazy<IReadOnlyList<CoinHistory>> _histories = new(LoadAll);

    public IReadOnlyList<CoinHistory> Coins => _histories.Value;

    private static IReadOnlyList<CoinHistory> LoadAll()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var result = new List<CoinHistory>();

        foreach (var (symbol, name) in CoinDefinitions)
        {
            using var stream = assembly.GetManifestResourceStream($"{symbol}.txt");
            if (stream is null)
            {
                continue;
            }

            using var reader = new StreamReader(stream);
            var candles = new List<CoinPrice>();
            while (reader.ReadLine() is { } line)
            {
                if (line.Length == 0 || line.StartsWith("Date;", StringComparison.Ordinal))
                {
                    continue;
                }
                candles.Add(CoinHistory.ParseLine(line));
            }

            result.Add(new CoinHistory(symbol, name, candles));
        }

        return result;
    }
}
