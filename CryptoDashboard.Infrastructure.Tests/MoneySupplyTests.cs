using CryptoDashboard.Infrastructure.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class MoneySupplyCsvTests
{
    [TestMethod]
    public void ReadPoints_ReadsDateAndValue_SkippingTheHeaderAndBlankLines()
    {
        var text = "Date;Value\n" +
                   "2020-01-01;15454.7\n" +
                   "\n" +
                   "2020-02-01;15532.1\n";

        var points = MoneySupplyCsv.ReadPoints(new StringReader(text));

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(new DateOnly(2020, 2, 1), points[1].Date);
        Assert.AreEqual(15532.1m, points[1].Value);
    }
}

[TestClass]
public class EmbeddedMoneySupplyTests
{
    [TestMethod]
    public void UsdM2_IsLoadedFromTheEmbeddedFile()
    {
        var series = new EmbeddedMoneySupply().UsdM2;

        Assert.IsNotNull(series);
        Assert.AreEqual("M2SL", series.Code);
        Assert.AreEqual("billions of USD", series.Unit);
        Assert.IsNotEmpty(series.Points);
        Assert.IsTrue(series.Points.Zip(series.Points.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsNotNull(series.Latest);
    }
}
