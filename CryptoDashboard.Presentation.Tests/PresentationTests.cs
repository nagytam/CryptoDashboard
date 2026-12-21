using CryptoDashboard.Charts;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Simulation;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class ChartMappingTests
{
    [TestMethod]
    public void ChartCandle_ConvertsTheDateAndPricesForTheChart()
    {
        var candle = new CoinPrice(new DateOnly(2024, 1, 5), 100.5m, 110m, 99m, 105m, 1234m);

        var chart = ChartCandle.From(candle);

        Assert.AreEqual(new DateTime(2024, 1, 5), chart.Date);
        Assert.AreEqual(100.5, chart.Open);
        Assert.AreEqual(110, chart.High);
        Assert.AreEqual(99, chart.Low);
        Assert.AreEqual(105, chart.Close);
        Assert.AreEqual(1234, chart.Volume);
    }

    [TestMethod]
    public void ChartPoint_ConvertsTheEquityValueForTheLineSeries()
    {
        var point = ChartPoint.From(new EquityPoint(new DateOnly(2024, 2, 1), 1250.75m));

        Assert.AreEqual(new DateTime(2024, 2, 1), point.Date);
        Assert.AreEqual(1250.75, point.Value);
    }
}

[TestClass]
public class PriceStyleTests
{
    [TestMethod]
    public void ChangeClass_IsMutedWithoutAValue()
    {
        Assert.AreEqual("text-muted", PriceStyle.ChangeClass(null));
    }

    [TestMethod]
    [DataRow(0d, "text-success")]
    [DataRow(2.5, "text-success")]
    [DataRow(-0.1, "text-danger")]
    public void ChangeClass_IsGreenForGainsAndRedForLosses(double percent, string expected)
    {
        Assert.AreEqual(expected, PriceStyle.ChangeClass((decimal)percent));
    }
}
