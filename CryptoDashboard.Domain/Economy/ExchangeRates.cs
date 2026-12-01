namespace CryptoDashboard.Domain.Economy;

/// <summary>One day's exchange rate: one unit of the base currency buys <see cref="Rate"/> units of the quote currency.</summary>
public sealed record ExchangeRatePoint(DateOnly Date, decimal Rate);

/// <summary>
/// A daily exchange rate series in ascending date order. One unit of <see cref="Base"/> buys
/// <see cref="ExchangeRatePoint.Rate"/> units of <see cref="Quote"/>: EUR to USD 1.0894 means one euro is 1.0894 dollars.
/// Days without a rate are not stored.
/// </summary>
public sealed record ExchangeRateHistory(string Base, string Quote, string Name, IReadOnlyList<ExchangeRatePoint> Points)
{
    /// <summary>
    /// The rate on the date, or on the last rate day before it: a weekend or a holiday keeps the rate of the day before.
    /// Null when the date is before the first rate.
    /// </summary>
    public decimal? RateOn(DateOnly date)
    {
        var low = 0;
        var high = Points.Count - 1;
        decimal? found = null;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (Points[middle].Date <= date)
            {
                found = Points[middle].Rate;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return found;
    }
}

/// <summary>Converts amounts between currencies with historical exchange rates. US dollars are the hub currency.</summary>
public static class CurrencyConversion
{
    public const string HubCurrency = "USD";

    /// <summary>
    /// Converts an amount from one currency to another at the rates of the given day. Each currency is converted to
    /// US dollars and then to the target, so a series quoted against dollars is enough for any pair. Null when a rate
    /// the conversion needs is missing.
    /// </summary>
    public static decimal? ConvertAmount(
        IReadOnlyList<ExchangeRateHistory> series, decimal amount, string from, string to, DateOnly date)
    {
        if (from == to)
        {
            return amount;
        }

        var dollars = ToDollars(series, amount, from, date);
        return dollars is null ? null : FromDollars(series, dollars.Value, to, date);
    }

    /// <summary>
    /// Every currency code the series can convert to or from, US dollars included, in alphabetical order. A currency
    /// is listed only when a series links it to dollars, because that is the only way a conversion can reach it.
    /// </summary>
    public static IReadOnlyList<string> Currencies(IReadOnlyList<ExchangeRateHistory> series) =>
        series
            .SelectMany(s => new[] { s.Base, s.Quote })
            .Append(HubCurrency)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(code => code, StringComparer.Ordinal)
            .ToList();

    /// <summary>
    /// The daily rates of one currency against US dollars: the units of the currency that one US dollar buys, on each
    /// day its series has a rate. Null when the currency is US dollars itself or no series links it to dollars.
    /// </summary>
    public static IReadOnlyList<ExchangeRatePoint>? PerDollarSeries(IReadOnlyList<ExchangeRateHistory> series, string currency)
    {
        if (currency == HubCurrency)
        {
            return null;
        }

        var link = series.FirstOrDefault(s =>
            (s.Base == currency && s.Quote == HubCurrency) || (s.Base == HubCurrency && s.Quote == currency));
        if (link is null)
        {
            return null;
        }

        var points = new List<ExchangeRatePoint>(link.Points.Count);
        foreach (var point in link.Points)
        {
            if (point.Rate <= 0)
            {
                continue;
            }

            // A series quoted in dollars (USD to JPY) already gives units per dollar; one quoted in the currency inverts.
            points.Add(new ExchangeRatePoint(point.Date, link.Base == HubCurrency ? point.Rate : 1m / point.Rate));
        }

        return points;
    }

    /// <summary>
    /// The newest day that any series has a rate for: the day a "latest" conversion uses. Null when no series has a rate.
    /// </summary>
    public static DateOnly? LatestDate(IReadOnlyList<ExchangeRateHistory> series)
    {
        DateOnly? latest = null;
        foreach (var s in series.Where(s => s.Points.Count > 0))
        {
            var newest = s.Points[^1].Date;
            if (latest is not { } current || newest > current)
            {
                latest = newest;
            }
        }

        return latest;
    }

    // The amount of US dollars that the amount of the currency is worth on the date.
    private static decimal? ToDollars(IReadOnlyList<ExchangeRateHistory> series, decimal amount, string currency, DateOnly date)
    {
        if (currency == HubCurrency)
        {
            return amount;
        }

        // A series that quotes the currency in dollars multiplies; one that quotes dollars in the currency divides.
        var quoted = series.FirstOrDefault(s => s.Base == currency && s.Quote == HubCurrency)?.RateOn(date);
        if (quoted is not null)
        {
            return amount * quoted.Value;
        }

        var inverse = series.FirstOrDefault(s => s.Base == HubCurrency && s.Quote == currency)?.RateOn(date);
        return inverse is > 0 ? amount / inverse.Value : null;
    }

    // The amount of the currency that the amount of US dollars buys on the date.
    private static decimal? FromDollars(IReadOnlyList<ExchangeRateHistory> series, decimal dollars, string currency, DateOnly date)
    {
        if (currency == HubCurrency)
        {
            return dollars;
        }

        // A series that quotes dollars in the currency multiplies; one that quotes the currency in dollars divides.
        var quoted = series.FirstOrDefault(s => s.Base == HubCurrency && s.Quote == currency)?.RateOn(date);
        if (quoted is not null)
        {
            return dollars * quoted.Value;
        }

        var inverse = series.FirstOrDefault(s => s.Base == currency && s.Quote == HubCurrency)?.RateOn(date);
        return inverse is > 0 ? dollars / inverse.Value : null;
    }
}
