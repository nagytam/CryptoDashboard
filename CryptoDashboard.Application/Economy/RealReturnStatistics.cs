using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Economy;

/// <summary>One month with both a coin's last close and a consumer price index value.</summary>
/// <param name="Date">The first day of the month.</param>
/// <param name="Close">The coin's last close of the month, in USD.</param>
/// <param name="Cpi">The consumer price index of the month.</param>
public sealed record InflationMonth(DateOnly Date, decimal Close, decimal Cpi);

/// <summary>The return of a coin over a period, before and after inflation, in percent.</summary>
/// <param name="Nominal">The change of the price in dollars.</param>
/// <param name="Inflation">The change of the consumer price index over the same months.</param>
/// <param name="Real">The change of the price after removing the inflation: (1 + nominal) / (1 + inflation) - 1.</param>
public sealed record RealReturn(decimal Nominal, decimal Inflation, decimal Real);

/// <summary>
/// Coin returns after inflation. Months are the unit: the last close of each month is set against the consumer price
/// index of the same month. Kept free of UI code so it can be tested directly.
/// </summary>
public static class RealReturnStatistics
{
    /// <summary>The months that have both a last close and a consumer price index value, in date order.</summary>
    public static IReadOnlyList<InflationMonth> Monthly(IReadOnlyList<CoinPrice> candles, IReadOnlyList<ConsumerPricePoint> cpi)
    {
        var cpiByMonth = cpi.ToDictionary(point => new DateOnly(point.Date.Year, point.Date.Month, 1), point => point.Value);
        return GrowthStatistics.LastOfMonth(candles.Select(candle => (candle.Date, candle.Close)))
            .Where(month => cpiByMonth.ContainsKey(month.Date) && cpiByMonth[month.Date] != 0)
            .Select(month => new InflationMonth(month.Date, month.Value, cpiByMonth[month.Date]))
            .ToList();
    }

    /// <summary>The months that have ended by the given day. The month the day falls in is still open, so it is left out.</summary>
    public static IReadOnlyList<InflationMonth> Completed(IReadOnlyList<InflationMonth> months, DateOnly today)
    {
        var openMonth = new DateOnly(today.Year, today.Month, 1);
        return months.Where(month => month.Date < openMonth).ToList();
    }

    /// <summary>
    /// The price in the money of the last month: each month's close divided by its index and multiplied by the latest index.
    /// It follows the real value of the coin, so a line that rises here beats inflation.
    /// </summary>
    public static IReadOnlyList<(DateOnly Date, decimal Value)> RealPrice(IReadOnlyList<InflationMonth> months)
    {
        if (months.Count == 0)
        {
            return [];
        }

        var latestCpi = months[^1].Cpi;
        return months.Select(month => (month.Date, month.Close / month.Cpi * latestCpi)).ToList();
    }

    /// <summary>
    /// The return from the month one period before the latest month up to the latest month. Null when the earlier month
    /// is not in the series. Periods are whole years, counted back from the latest month.
    /// </summary>
    public static RealReturn? OverYears(IReadOnlyList<InflationMonth> months, int years)
    {
        if (months.Count == 0)
        {
            return null;
        }

        var latest = months[^1];
        var start = months.FirstOrDefault(month => month.Date == latest.Date.AddYears(-years));
        if (start is null || start.Close == 0 || start.Cpi == 0)
        {
            return null;
        }

        var nominal = (latest.Close - start.Close) / start.Close;
        var inflation = (latest.Cpi - start.Cpi) / start.Cpi;
        var real = (1 + nominal) / (1 + inflation) - 1;
        return new RealReturn(nominal * 100m, inflation * 100m, real * 100m);
    }
}
