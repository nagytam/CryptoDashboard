using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The exchange rate files embedded into this assembly at build time. The files are produced by the CryptoUpdater
/// console app from the FRED series of the Federal Reserve's H.10 release. A series whose file is missing is left out.
/// </summary>
public sealed class EmbeddedExchangeRates : IExchangeRateHistory
{
    // The FRED series, the currencies it converts between, and its name. FRED sets the direction per series:
    // DEXUSEU is US dollars per euro, so the base is EUR; DEXJPUS is yen per US dollar, so the base is USD.
    private static readonly (string Id, string Base, string Quote, string Name)[] Known =
    [
        ("DEXUSEU", "EUR", "USD", "Euro to US dollar"),
        ("DEXUSUK", "GBP", "USD", "British pound to US dollar"),
        ("DEXUSAL", "AUD", "USD", "Australian dollar to US dollar"),
        ("DEXJPUS", "USD", "JPY", "US dollar to Japanese yen"),
        ("DEXCAUS", "USD", "CAD", "US dollar to Canadian dollar"),
        ("DEXSZUS", "USD", "CHF", "US dollar to Swiss franc"),
        ("DEXCHUS", "USD", "CNY", "US dollar to Chinese yuan"),
        ("DEXINUS", "USD", "INR", "US dollar to Indian rupee"),
        ("DEXKOUS", "USD", "KRW", "US dollar to South Korean won"),
        ("DEXMXUS", "USD", "MXN", "US dollar to Mexican peso"),
    ];

    private readonly Lazy<IReadOnlyList<ExchangeRateHistory>> _series;

    public EmbeddedExchangeRates()
    {
        _series = new Lazy<IReadOnlyList<ExchangeRateHistory>>(() => Load());
    }

    public IReadOnlyList<ExchangeRateHistory> Series => _series.Value;

    /// <summary>The embedded resource name of a FRED series, as set in the project file.</summary>
    public static string FileName(string seriesId) => $"fx/{seriesId}.txt.gz";

    private static IReadOnlyList<ExchangeRateHistory> Load()
    {
        var series = new List<ExchangeRateHistory>();
        foreach (var (id, baseCode, quote, name) in Known)
        {
            using var reader = DataFeedStore.OpenText(FileName(id));
            if (reader is null)
            {
                continue;
            }
            series.Add(new ExchangeRateHistory(baseCode, quote, name, ExchangeRateCsv.ReadPoints(reader)));
        }

        return series;
    }
}
