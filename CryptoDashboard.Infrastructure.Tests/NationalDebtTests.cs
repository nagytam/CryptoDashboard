using CryptoDashboard.Infrastructure.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class NationalDebtCsvTests
{
    [TestMethod]
    public void ReadPoints_ReadsDateAndValue_SkippingTheHeaderAndBlankLines()
    {
        var text = "Date;Value\n" +
                   "2026-01-01;39065421.000000000\n" +
                   "\n" +
                   "2026-04-01;39462398.000000000\n";

        var points = NationalDebtCsv.ReadPoints(new StringReader(text));

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(new DateOnly(2026, 4, 1), points[1].Date);
        Assert.AreEqual(39462398m, points[1].Value);
    }
}

[TestClass]
public class EmbeddedNationalDebtTests
{
    [TestMethod]
    public void UsTotalDebt_IsLoadedFromTheEmbeddedFile()
    {
        var series = new EmbeddedNationalDebt().UsTotalDebt;

        Assert.IsNotNull(series);
        Assert.AreEqual("GFDEBTN", series.Code);
        Assert.AreEqual("millions of USD", series.Unit);
        Assert.IsNotEmpty(series.Points);
        Assert.IsTrue(series.Points.Zip(series.Points.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsNotNull(series.Latest);
    }
}
