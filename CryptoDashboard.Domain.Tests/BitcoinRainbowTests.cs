using CryptoDashboard.Domain.Rainbow;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BitcoinRainbowTests
{
    // Days since the genesis block: 100, 1,000 and 10,000 days.
    private static readonly DateOnly Day100 = BitcoinRainbow.Genesis.AddDays(100);
    private static readonly DateOnly Day1000 = BitcoinRainbow.Genesis.AddDays(1000);
    private static readonly DateOnly Day10000 = BitcoinRainbow.Genesis.AddDays(10000);

    // A price of 10 times the days squared lies exactly on a straight line in log-log axes, with slope 2 and intercept 1.
    private static readonly (DateOnly Date, decimal Close)[] PowerLaw =
    [
        (Day100, 100_000m),
        (Day1000, 10_000_000m),
        (Day10000, 1_000_000_000m),
    ];

    [TestMethod]
    public void Fit_RecoversTheLineOfAPowerLaw()
    {
        var fit = BitcoinRainbow.Fit(PowerLaw);

        Assert.IsNotNull(fit);
        Assert.AreEqual(2d, fit.Slope, 1e-9);
        Assert.AreEqual(1d, fit.Intercept, 1e-9);
    }

    [TestMethod]
    public void TrendOn_IsThePriceOfTheLine()
    {
        var fit = BitcoinRainbow.Fit(PowerLaw)!;

        Assert.AreEqual(10_000_000m, fit.TrendOn(Day1000), 1m);
    }

    [TestMethod]
    public void Fit_IsMissingWithoutTwoPositivePrices()
    {
        Assert.IsNull(BitcoinRainbow.Fit([(Day100, 0m)]));
        Assert.IsNull(BitcoinRainbow.Fit([(Day100, 1m), (Day100, 2m)]));
    }

    [TestMethod]
    public void Boundaries_AreTheTrendScaledByTheOffsets()
    {
        var fit = BitcoinRainbow.Fit(PowerLaw)!;
        var trend = fit.TrendOn(Day1000);

        // The offset of boundary 3 is zero, so it is the trend itself.
        Assert.AreEqual(trend, BitcoinRainbow.BoundaryOn(fit, Day1000, 3), 1m);
        Assert.AreEqual(trend * (decimal)Math.Pow(10, 0.3), BitcoinRainbow.BoundaryOn(fit, Day1000, 4), 1m);
    }

    [TestMethod]
    public void BandOf_PlacesAPriceInTheBandBetweenItsBoundaries()
    {
        var fit = BitcoinRainbow.Fit(PowerLaw)!;
        var trend = fit.TrendOn(Day1000);

        Assert.AreEqual(3, BitcoinRainbow.BandOf(fit, Day1000, trend * (decimal)Math.Pow(10, 0.15)), "between the trend and the next boundary");
        Assert.AreEqual(0, BitcoinRainbow.BandOf(fit, Day1000, trend * (decimal)Math.Pow(10, -0.8)), "the lowest band");
        Assert.AreEqual(BitcoinRainbow.BandCount - 1, BitcoinRainbow.BandOf(fit, Day1000, trend * (decimal)Math.Pow(10, 1.4)), "the highest band");
    }

    [TestMethod]
    public void BandOf_ReportsPricesOutsideTheBands()
    {
        var fit = BitcoinRainbow.Fit(PowerLaw)!;
        var trend = fit.TrendOn(Day1000);

        Assert.AreEqual(-1, BitcoinRainbow.BandOf(fit, Day1000, trend * (decimal)Math.Pow(10, -1.5)));
        Assert.AreEqual(-1, BitcoinRainbow.BandOf(fit, Day1000, 0m));
        Assert.AreEqual(BitcoinRainbow.BandCount, BitcoinRainbow.BandOf(fit, Day1000, trend * (decimal)Math.Pow(10, 2.5)));
    }
}
