using System.Globalization;

namespace CryptoUpdater;

/// <summary>
/// The exchange rates the stock figures are converted to US dollars with, from the FRED series in the "fx" folder that the
/// FRED step writes: Swiss francs per US dollar (DEXSZUS), US dollars per euro (DEXUSEU) and Hungarian forints per US dollar
/// (DEXHUUS). The forint series is optional: until the FRED step has written it, Hungarian stocks are skipped, so the run
/// does not fail. A rate is the last one on or before the day asked for, because FRED has no rate on the days when a
/// market in the series is closed.
/// </summary>
internal sealed class FxRates
{
    private readonly List<(DateOnly Date, decimal Rate)> _chfPerUsd;
    private readonly List<(DateOnly Date, decimal Rate)> _usdPerEur;
    private readonly List<(DateOnly Date, decimal Rate)>? _hufPerUsd;

    // The optional currencies, each as US dollars per unit of the currency, keyed by its code (JPY, GBP, CAD, AUD).
    private readonly Dictionary<string, List<(DateOnly Date, decimal Rate)>> _usdPerUnit;

    /// <summary>Builds the rates from their series, in any order. The first two must have at least one rate each.</summary>
    /// <param name="usdPerUnit">Optional rates of other currencies, as US dollars per unit of the currency, keyed by its code.</param>
    public FxRates(
        IEnumerable<(DateOnly Date, decimal Rate)> chfPerUsd,
        IEnumerable<(DateOnly Date, decimal Rate)> usdPerEur,
        IEnumerable<(DateOnly Date, decimal Rate)>? hufPerUsd = null,
        IReadOnlyDictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>? usdPerUnit = null)
    {
        _chfPerUsd = Sorted(chfPerUsd, "CHF per US dollar");
        _usdPerEur = Sorted(usdPerEur, "US dollars per euro");
        _hufPerUsd = hufPerUsd is null ? null : Sorted(hufPerUsd, "HUF per US dollar");
        _usdPerUnit = (usdPerUnit ?? new Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>())
            .ToDictionary(pair => pair.Key, pair => Sorted(pair.Value, $"US dollars per {pair.Key}"), StringComparer.Ordinal);
    }

    /// <summary>
    /// Reads the FRED series from the folder: DEXSZUS.txt.gz and DEXUSEU.txt.gz are required, DEXHUUS.txt.gz is optional.
    /// </summary>
    /// <remarks>
    /// The optional series are read when their file exists: DEXJPUS (yen per US dollar), DEXCAUS (Canadian dollars per US dollar),
    /// DEXUSUK (US dollars per pound) and DEXUSAL (US dollars per Australian dollar). The first two are inverted.
    /// </remarks>
    public static FxRates Load(string directory) => new(
        ReadSeries(Path.Combine(directory, "DEXSZUS.txt.gz")),
        ReadSeries(Path.Combine(directory, "DEXUSEU.txt.gz")),
        File.Exists(Path.Combine(directory, "DEXHUUS.txt.gz"))
            ? ReadSeries(Path.Combine(directory, "DEXHUUS.txt.gz"))
            : null,
        OptionalUsdPerUnit(directory));

    /// <summary>True when the currency has a rate, so a figure in it can be converted to US dollars.</summary>
    public bool Supports(string currency) => currency switch
    {
        "USD" or "CHF" or "EUR" => true,
        "HUF" => _hufPerUsd is not null,
        _ => _usdPerUnit.ContainsKey(currency),
    };

    /// <summary>
    /// The value of one unit of the currency in US dollars on the day (or the last day before it). USD is 1.
    /// Throws for a currency without a rate, so a figure is never stored in an unknown currency.
    /// </summary>
    public decimal UsdPerUnit(string currency, DateOnly day) => currency switch
    {
        "USD" => 1m,
        "CHF" => 1m / OnOrBefore(_chfPerUsd, day, currency),
        "EUR" => OnOrBefore(_usdPerEur, day, currency),
        "HUF" when _hufPerUsd is not null => 1m / OnOrBefore(_hufPerUsd, day, currency),
        _ when _usdPerUnit.ContainsKey(currency) => OnOrBefore(_usdPerUnit[currency], day, currency),
        _ => throw new InvalidOperationException($"No exchange rate is known for {currency}."),
    };

    // The optional currencies whose file exists, as US dollars per unit. FRED quotes yen and Canadian dollars per US dollar, so they are inverted.
    private static Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>> OptionalUsdPerUnit(string directory)
    {
        var result = new Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>(StringComparer.Ordinal);
        Optional(directory, "DEXJPUS", "JPY", invert: true, result);
        Optional(directory, "DEXCAUS", "CAD", invert: true, result);
        Optional(directory, "DEXUSUK", "GBP", invert: false, result);
        Optional(directory, "DEXUSAL", "AUD", invert: false, result);
        return result;
    }

    private static void Optional(string directory, string seriesId, string currency, bool invert, Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>> result)
    {
        var path = Path.Combine(directory, $"{seriesId}.txt.gz");
        if (!File.Exists(path))
        {
            return;
        }

        result[currency] = ReadSeries(path).Select(rate => (rate.Date, invert ? 1m / rate.Rate : rate.Rate)).ToList();
    }

    private static decimal OnOrBefore(List<(DateOnly Date, decimal Rate)> series, DateOnly day, string currency)
    {
        // The series is sorted by date, so the last rate on or before the day is found by a binary search.
        var low = 0;
        var high = series.Count - 1;
        var found = -1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (series[middle].Date <= day)
            {
                found = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return found >= 0
            ? series[found].Rate
            : throw new InvalidOperationException($"No {currency} exchange rate on or before {day:yyyy-MM-dd}.");
    }

    private static List<(DateOnly Date, decimal Rate)> Sorted(IEnumerable<(DateOnly Date, decimal Rate)> series, string name)
    {
        var rates = series.OrderBy(rate => rate.Date).ToList();
        if (rates.Count == 0)
        {
            throw new InvalidOperationException($"The exchange rates of {name} are missing.");
        }

        return rates;
    }

    // A FRED file: a "Date;Value" header, then one row per day with a rate. Rows that are not a date and a number are skipped.
    private static List<(DateOnly Date, decimal Rate)> ReadSeries(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"The exchange rate file {path} is missing; run the updater's FRED step first.");
        }

        var rates = new List<(DateOnly, decimal)>();
        foreach (var line in GzipFile.ReadLines(path).Skip(1))
        {
            var parts = line.Split(';');
            if (parts.Length == 2
                && DateOnly.TryParseExact(parts[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                && decimal.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var rate)
                && rate > 0)
            {
                rates.Add((date, rate));
            }
        }

        return rates;
    }
}
