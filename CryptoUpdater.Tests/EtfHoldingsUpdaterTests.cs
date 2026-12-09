using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class EtfHoldingsUpdaterTests
{
    [TestMethod]
    public void Row_HasTheReportDayNotTheRunDay()
    {
        var row = EtfHoldingsUpdater.Row(new DateOnly(2026, 12, 8), "IBIT", 1_249_560_000m, 709_843.5m);

        CollectionAssert.AreEqual(new[] { "2026-12-08", "IBIT", "1249560000", "709843.5" }, row);
    }

    [TestMethod]
    public void Issuers_IncludeIbit()
    {
        Assert.IsTrue(EtfHoldingsUpdater.Issuers.Any(issuer => issuer.Ticker == "IBIT"));
    }
}
