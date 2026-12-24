using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsCsvTests
{
    private static Holding Coin(decimal amount, decimal? costPrice) =>
        new(Guid.NewGuid(), "BTCUSDT", amount, new DateOnly(2025, 3, 1), costPrice, null);

    [TestMethod]
    public void ToCsv_StartsWithTheHeaderRow()
    {
        var csv = HoldingsCsv.ToCsv([]);

        Assert.AreEqual(string.Join(',', HoldingsCsv.Headers) + "\r\n", csv);
    }

    [TestMethod]
    public void ToCsv_PricedHolding_WritesTheValuesInUsDollars()
    {
        var line = new HoldingLine(
            Coin(0.5m, 20000m),
            HoldingStatus.Priced,
            new HoldingPrice(40000m, null, IsLive: true),
            Value: 20000m,
            Cost: 10000m,
            ProfitLoss: 10000m);

        var row = HoldingsCsv.ToCsv([line]).Split("\r\n")[1];

        Assert.AreEqual("BTCUSDT,,coin,,,0.5,2025-03-01,20000,USD,,,Priced,40000,20000,10000,10000", row);
    }

    [TestMethod]
    public void ToCsv_UnpricedHolding_LeavesThePriceColumnsEmpty()
    {
        var line = new HoldingLine(Coin(2m, null), HoldingStatus.NoPrice, null, null, null, null);

        var row = HoldingsCsv.ToCsv([line]).Split("\r\n")[1];

        Assert.AreEqual("BTCUSDT,,coin,,,2,2025-03-01,,USD,,,NoPrice,,,,", row);
    }

    [TestMethod]
    public void ToCsv_NoteWithCommaAndQuote_IsQuoted()
    {
        var holding = new Holding(Guid.NewGuid(), "BTCUSDT", 1m, null, null, "bought at \"the dip\", twice");
        var line = new HoldingLine(holding, HoldingStatus.NoPrice, null, null, null, null);

        var row = HoldingsCsv.ToCsv([line]).Split("\r\n")[1];

        StringAssert.Contains(row, ",\"bought at \"\"the dip\"\", twice\",");
    }

    [TestMethod]
    public void ToFileBytes_StartsWithTheUtf8ByteOrderMark()
    {
        var bytes = HoldingsCsv.ToFileBytes("Name\r\n");

        CollectionAssert.AreEqual(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
    }

    [TestMethod]
    public void FileName_CarriesTheDay()
    {
        Assert.AreEqual("cryptodashboard-holdings-2026-12-07.csv", HoldingsCsv.FileName(new DateOnly(2026, 12, 7)));
    }
}
