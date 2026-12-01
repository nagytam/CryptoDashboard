using CryptoDashboard.Infrastructure.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class ExchangeRateCsvTests
{
    [TestMethod]
    public void ReadPoints_ReadsDateAndRate_SkippingTheHeaderAndBlankLines()
    {
        var text = "Date;Value\n" +
                   "2026-11-23;1.0894\n" +
                   "\n" +
                   "2026-11-24;1.0912\n";

        var points = ExchangeRateCsv.ReadPoints(new StringReader(text));

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(new DateOnly(2026, 11, 24), points[1].Date);
        Assert.AreEqual(1.0912m, points[1].Rate);
    }
}

[TestClass]
public class EmbeddedExchangeRatesTests
{
    [TestMethod]
    public void Series_AreLoadedFromTheEmbeddedFiles()
    {
        var series = new EmbeddedExchangeRates().Series;

        Assert.IsNotEmpty(series);
        var euro = series.Single(s => s.Base == "EUR" && s.Quote == "USD");
        Assert.IsNotEmpty(euro.Points);
        Assert.IsTrue(euro.Points.Zip(euro.Points.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(series.Any(s => s.Base == "USD" && s.Quote == "JPY"));
    }
}
