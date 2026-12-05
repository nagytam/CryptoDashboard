namespace CryptoDashboard.Domain.Derivatives;

/// <summary>
/// The options market of one currency on one day, taken from the order book at the time of the update: the open interest,
/// the 24-hour volume of the calls and the puts, and the 30-day at-the-money implied volatility. Amounts are in US dollars.
/// </summary>
/// <param name="Date">The day the snapshot was taken.</param>
/// <param name="Currency">BTC or ETH.</param>
/// <param name="SpotUsd">The average price of the underlying across the listed options.</param>
/// <param name="ImpliedVolatility30d">The implied volatility of the at-the-money options that expire nearest 30 days ahead, in percent a year. Null when the market has none.</param>
public sealed record OptionsDay(
    DateOnly Date,
    string Currency,
    decimal SpotUsd,
    decimal CallOpenInterestUsd,
    decimal PutOpenInterestUsd,
    decimal CallVolumeUsd,
    decimal PutVolumeUsd,
    decimal? ImpliedVolatility30d)
{
    /// <summary>Puts over calls by open interest. Above 1 means more puts are open; null when no calls are open.</summary>
    public decimal? PutCallOpenInterestRatio => CallOpenInterestUsd > 0m ? PutOpenInterestUsd / CallOpenInterestUsd : null;

    /// <summary>The open interest of both sides, in US dollars.</summary>
    public decimal TotalOpenInterestUsd => CallOpenInterestUsd + PutOpenInterestUsd;
}

/// <summary>One listed option, read from its instrument name, for example "BTC-18DEC26-50000-C".</summary>
public sealed record OptionInstrument(string Currency, DateOnly Expiry, decimal Strike, bool IsCall)
{
    private static readonly string[] MonthCodes =
        ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];

    /// <summary>
    /// Reads the currency, expiry, strike and type of an option. The expiry is the day, a three-letter month and the two-digit
    /// year, as the exchange writes it (9DEC26 is 9 December 2026). Returns null for any other name.
    /// </summary>
    public static OptionInstrument? Parse(string name)
    {
        var parts = name.Split('-');
        if (parts.Length != 4 || parts[3] is not ("C" or "P")
            || !decimal.TryParse(parts[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var strike))
        {
            return null;
        }

        var expiry = ParseExpiry(parts[1]);
        return expiry is null ? null : new OptionInstrument(parts[0], expiry.Value, strike, parts[3] == "C");
    }

    private static DateOnly? ParseExpiry(string code)
    {
        // The day is the digits before the month, the year the last two digits after it.
        var monthStart = code.IndexOfAny("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray());
        if (monthStart <= 0 || code.Length != monthStart + 5)
        {
            return null;
        }

        var month = Array.IndexOf(MonthCodes, code.Substring(monthStart, 3));
        if (month < 0
            || !int.TryParse(code.AsSpan(0, monthStart), out var day)
            || !int.TryParse(code.AsSpan(monthStart + 3), out var year))
        {
            return null;
        }

        try
        {
            return new DateOnly(2000 + year, month + 1, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }
}

/// <summary>A quote of one option: its instrument, its mark implied volatility in percent, and the underlying price it was quoted at.</summary>
public sealed record OptionQuote(OptionInstrument Instrument, decimal MarkIvPercent, decimal UnderlyingUsd);

public static class OptionsMarket
{
    /// <summary>The expiry that the 30-day volatility uses is the one nearest to this many days ahead.</summary>
    public const int TargetDays = 30;

    /// <summary>Expiries closer than this are skipped: their volatility reflects the last days, not a month.</summary>
    public const int MinimumDays = 7;

    /// <summary>
    /// The 30-day at-the-money implied volatility: the expiry nearest to <see cref="TargetDays"/> days ahead (at least
    /// <see cref="MinimumDays"/>), and at that expiry the strike nearest the underlying. The volatility is the average of the call
    /// and the put at that strike, or of whichever of the two is quoted. Null when no such quote exists.
    /// </summary>
    public static decimal? ThirtyDayAtmVolatility(IReadOnlyList<OptionQuote> quotes, DateOnly today, decimal spotUsd)
    {
        var candidates = quotes
            .Where(quote => quote.MarkIvPercent > 0m && (quote.Instrument.Expiry.DayNumber - today.DayNumber) >= MinimumDays)
            .ToList();
        if (candidates.Count == 0)
        {
            return null;
        }

        var expiry = candidates
            .Select(quote => quote.Instrument.Expiry)
            .Distinct()
            .OrderBy(date => Math.Abs((date.DayNumber - today.DayNumber) - TargetDays))
            .First();

        var atExpiry = candidates.Where(quote => quote.Instrument.Expiry == expiry).ToList();
        var strike = atExpiry
            .Select(quote => quote.Instrument.Strike)
            .Distinct()
            .OrderBy(value => Math.Abs(value - spotUsd))
            .First();

        var atStrike = atExpiry.Where(quote => quote.Instrument.Strike == strike).Select(quote => quote.MarkIvPercent).ToList();
        return atStrike.Count == 0 ? null : atStrike.Average();
    }
}
