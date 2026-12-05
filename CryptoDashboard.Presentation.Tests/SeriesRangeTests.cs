using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class SeriesRangeTests
{
    [TestMethod]
    public void Start_CountsBackFromTheLatestDay()
    {
        var latest = new DateOnly(2026, 12, 5);

        Assert.AreEqual(new DateOnly(2026, 11, 5), SeriesRange.Start(latest, StockIndexTimeframe.Month));
        Assert.AreEqual(new DateOnly(2025, 12, 5), SeriesRange.Start(latest, StockIndexTimeframe.Year));
        Assert.AreEqual(new DateOnly(2021, 12, 5), SeriesRange.Start(latest, StockIndexTimeframe.FiveYears));
        Assert.AreEqual(DateOnly.MinValue, SeriesRange.Start(latest, StockIndexTimeframe.All));
    }

    [TestMethod]
    public void Points_KeepsTheRangeAndSkipsDaysWithoutAValue()
    {
        var rows = new (DateOnly Date, decimal? Value)[]
        {
            (new DateOnly(2025, 1, 1), 1m),
            (new DateOnly(2026, 11, 30), null),
            (new DateOnly(2026, 12, 1), 3m),
            (new DateOnly(2026, 12, 5), 5m),
        };

        var points = SeriesRange.Points(rows, row => row.Date, row => row.Value, StockIndexTimeframe.Month);

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(new DateOnly(2026, 12, 1), points[0].Date);
        Assert.AreEqual(5m, points[1].Value);
    }

    [TestMethod]
    public void Latest_IsTheLastValueThatExists()
    {
        var rows = new decimal?[] { 1m, 2m, null };

        Assert.AreEqual(2m, SeriesRange.Latest(rows, value => value));
        Assert.IsNull(SeriesRange.Latest(new decimal?[] { null }, value => value));
    }
}
