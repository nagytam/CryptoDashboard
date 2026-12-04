using CryptoDashboard.Domain.Commodities;
using CryptoDashboard.Domain.Network;
using CryptoDashboard.Domain.Tax;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class CommodityNetworkAndTaxTests
{
    [TestMethod]
    public void CommodityCodes_AreUniqueAndHaveAYahooSymbol()
    {
        var codes = CommodityCatalog.All.Select(commodity => commodity.Code).ToArray();

        Assert.AreEqual(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(CommodityCatalog.All.All(commodity => commodity.YahooSymbol.EndsWith("=F", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void CommodityGet_FindsTheCommodityOrThrows()
    {
        Assert.AreEqual("GC=F", CommodityCatalog.Get("GOLD").YahooSymbol);
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => CommodityCatalog.Get("NOPE"));
    }

    [TestMethod]
    public void BitcoinNetworkMetrics_ReadTheMatchingColumn()
    {
        var day = new BitcoinNetworkDay(new DateOnly(2026, 12, 1), 900_000_000m, 1.2e14m, 400_000m, 150_000m, 600_000m);

        Assert.AreEqual(900_000_000m, BitcoinNetworkMetrics.ValueOf(day, BitcoinNetworkMetric.HashRate));
        Assert.AreEqual(1.2e14m, BitcoinNetworkMetrics.ValueOf(day, BitcoinNetworkMetric.Difficulty));
        Assert.AreEqual(400_000m, BitcoinNetworkMetrics.ValueOf(day, BitcoinNetworkMetric.Transactions));
        Assert.AreEqual(150_000m, BitcoinNetworkMetrics.ValueOf(day, BitcoinNetworkMetric.Fees));
        Assert.AreEqual(600_000m, BitcoinNetworkMetrics.ValueOf(day, BitcoinNetworkMetric.UniqueAddresses));
    }

    [TestMethod]
    public void TaxCatalog_HasOneEntryPerCountryWithAnOfficialHttpsSource()
    {
        var codes = CryptoTaxCatalog.All.Select(rule => rule.CountryCode).ToArray();

        Assert.AreEqual(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
        foreach (var rule in CryptoTaxCatalog.All)
        {
            Assert.AreEqual(3, rule.CountryCode.Length, rule.CountryCode);
            Assert.IsTrue(rule.SourceUrl.StartsWith("https://", StringComparison.Ordinal), rule.CountryCode);
            Assert.IsFalse(string.IsNullOrWhiteSpace(rule.Gains), rule.CountryCode);
        }
    }
}
