namespace CryptoDashboard.Domain.Rainbow;

/// <summary>
/// A log-regression trend of the Bitcoin price: the straight line through the daily closes, drawn on a log10 scale against
/// the log10 of the days since the genesis block. Its value on a day is the trend price of that day.
/// </summary>
/// <param name="Slope">The slope of log10(price) against log10(days since genesis).</param>
/// <param name="Intercept">The intercept of that line.</param>
public sealed record RainbowFit(double Slope, double Intercept)
{
    /// <summary>The trend price on a day, in US dollars.</summary>
    public decimal TrendOn(DateOnly date) => (decimal)Math.Pow(10, Intercept + Slope * BitcoinRainbow.LogDays(date));
}

/// <summary>
/// The Bitcoin rainbow chart: the log-regression trend and eight bands drawn around it, each a fixed factor apart on a log scale.
/// This is an approximation built from the public idea of the chart (a log regression with bands above and below it). The band
/// offsets and the labels are this app's own choice, not the published values of any chart, and the fit uses only the
/// history the app embeds.
/// </summary>
public static class BitcoinRainbow
{
    /// <summary>The first block of Bitcoin. Days are counted from it.</summary>
    public static readonly DateOnly Genesis = new(2009, 1, 3);

    /// <summary>
    /// The boundaries of the bands in log10 units around the trend, lowest first. Band i lies between boundary i and boundary i+1,
    /// so there are one fewer bands than boundaries.
    /// </summary>
    public static readonly double[] Offsets = [-0.9, -0.6, -0.3, 0.0, 0.3, 0.6, 0.9, 1.2, 1.5];

    /// <summary>The number of bands between the boundaries.</summary>
    public static int BandCount => Offsets.Length - 1;

    /// <summary>The label of each band, lowest first. The labels describe the position in the band, not an investment decision.</summary>
    public static readonly string[] BandNames =
    [
        "Very low",
        "Low",
        "Below trend",
        "Near trend",
        "Above trend",
        "High",
        "Very high",
        "Extreme",
    ];

    /// <summary>The log10 of the days since the genesis block, for the day. The first day is one day after genesis, so the value is never undefined.</summary>
    public static double LogDays(DateOnly date) => Math.Log10(Math.Max(1, date.DayNumber - Genesis.DayNumber));

    /// <summary>
    /// The least-squares line through the log10 of the closes against the log10 of the days. Points with a price of zero or less
    /// are skipped. Null when fewer than two points remain, or when all of them fall on the same day.
    /// </summary>
    public static RainbowFit? Fit(IReadOnlyList<(DateOnly Date, decimal Close)> closes)
    {
        var points = closes
            .Where(point => point.Close > 0m)
            .Select(point => (X: LogDays(point.Date), Y: Math.Log10((double)point.Close)))
            .ToList();
        if (points.Count < 2)
        {
            return null;
        }

        var meanX = points.Average(point => point.X);
        var meanY = points.Average(point => point.Y);
        double covariance = 0, varianceX = 0;
        foreach (var (x, y) in points)
        {
            covariance += (x - meanX) * (y - meanY);
            varianceX += (x - meanX) * (x - meanX);
        }

        if (varianceX == 0)
        {
            return null;
        }

        var slope = covariance / varianceX;
        return new RainbowFit(slope, meanY - slope * meanX);
    }

    /// <summary>The price of one band boundary on a day, in US dollars. Boundary 0 is the lowest.</summary>
    public static decimal BoundaryOn(RainbowFit fit, DateOnly date, int boundary) =>
        (decimal)Math.Pow(10, Math.Log10((double)fit.TrendOn(date)) + Offsets[boundary]);

    /// <summary>
    /// The band a price is in on a day: 0 to <see cref="BandCount"/> - 1 for the bands, -1 below the lowest boundary and
    /// <see cref="BandCount"/> above the highest one.
    /// </summary>
    public static int BandOf(RainbowFit fit, DateOnly date, decimal price)
    {
        if (price <= 0m)
        {
            return -1;
        }

        var position = Math.Log10((double)price) - Math.Log10((double)fit.TrendOn(date));
        if (position < Offsets[0])
        {
            return -1;
        }

        for (var band = 0; band < BandCount; band++)
        {
            if (position < Offsets[band + 1])
            {
                return band;
            }
        }

        return BandCount;
    }
}
