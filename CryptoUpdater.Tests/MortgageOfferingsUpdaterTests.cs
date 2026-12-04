using CryptoUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class MortgageOfferingsUpdaterTests
{
    // The page keeps its table in a JSON settings block: one row per provider with a rate text per column.
    private const string Page =
        "<html><head><script type=\"application/json\" data-drupal-selector=\"drupal-settings-json\">" +
        "{\"path\":{\"baseUrl\":\"/\"},\"reMortgageRatesTable\":{\"options\":{},\"strings\":{},\"data\":{" +
        "\"header\":[],\"rows\":[" +
        "{\"provider\":\"acrevis Bank\",\"columns\":{" +
        "\"fixed1Years\":{\"string\":\"\",\"number\":0,\"column\":\"fixed1Years\"}," +
        "\"fixed2Years\":{\"string\":\"1.85%\",\"number\":1.85,\"column\":\"fixed2Years\"}," +
        "\"fixed10Years\":{\"string\":\"2.10%\",\"number\":2.1,\"column\":\"fixed10Years\"}," +
        "\"fixed15Years\":{\"string\":\"\",\"number\":0,\"column\":\"fixed15Years\"}," +
        "\"variableRate\":{\"string\":\"2.75%\",\"number\":2.75,\"column\":\"variableRate\"}}}," +
        "{\"provider\":\"Bank Y\",\"columns\":{" +
        "\"fixed1Years\":{\"string\":\"1.20%\",\"number\":1.2,\"column\":\"fixed1Years\"}," +
        "\"variableRate\":{\"string\":\"\",\"number\":0,\"column\":\"variableRate\"}}}," +
        "{\"provider\":\"Broken\",\"columns\":{\"fixed1Years\":{\"string\":\"n.a.\",\"number\":0}}}" +
        "],\"last_updated\":\"2026-12-04T00:00:00\"}}}</script></head><body></body></html>";

    [TestMethod]
    public void Parse_ReadsTheDayAndEachProvidersFixedAndVariableRates_SkippingRowsWithoutRates()
    {
        var (asOf, offers) = MortgageOfferingsUpdater.Parse(Page);

        Assert.AreEqual(new DateOnly(2026, 12, 4), asOf);
        CollectionAssert.AreEqual(new[] { "acrevis Bank", "Bank Y" }, offers.Select(offer => offer.Provider).ToArray());

        // Index 0 is the 1-year term. acrevis lists 2 and 10 years and a variable rate.
        var acrevis = offers[0];
        Assert.AreEqual(2, acrevis.FixedPercent.Count(rate => rate is not null));
        Assert.IsNull(acrevis.FixedPercent[0]);
        Assert.AreEqual(1.85m, acrevis.FixedPercent[1]);
        Assert.AreEqual(2.10m, acrevis.FixedPercent[9]);
        Assert.AreEqual(2.75m, acrevis.VariablePercent);

        // Bank Y offers only a 1-year fixed rate and no variable rate.
        var bankY = offers[1];
        Assert.AreEqual(1.20m, bankY.FixedPercent[0]);
        Assert.AreEqual(1, bankY.FixedPercent.Count(rate => rate is not null));
        Assert.IsNull(bankY.VariablePercent);
    }

    [TestMethod]
    public void Parse_WithoutTheRateTable_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => MortgageOfferingsUpdater.Parse("<html><body>No table</body></html>"));
    }

    [TestMethod]
    public void ToLines_WritesTheHeaderAndAnEmptyCellForEachTermTheProviderDoesNotOffer()
    {
        var (asOf, offers) = MortgageOfferingsUpdater.Parse(Page);

        var lines = MortgageOfferingsUpdater.ToLines(asOf, offers);

        Assert.AreEqual(3, lines.Count);
        Assert.AreEqual(
            "Provider;Fixed1Y;Fixed2Y;Fixed3Y;Fixed4Y;Fixed5Y;Fixed6Y;Fixed7Y;Fixed8Y;Fixed9Y;Fixed10Y;Fixed11Y;Fixed12Y;Fixed13Y;Fixed14Y;Fixed15Y;Variable;AsOf",
            lines[0]);

        var acrevis = lines[1].Split(';');
        Assert.AreEqual(18, acrevis.Length);
        Assert.AreEqual("acrevis Bank", acrevis[0]);
        Assert.AreEqual("1.85", acrevis[2]);
        Assert.AreEqual("2.10", acrevis[10]);
        Assert.AreEqual("", acrevis[15]);
        Assert.AreEqual("2.75", acrevis[16]);
        Assert.AreEqual("2026-12-04", acrevis[17]);

        var bankY = lines[2].Split(';');
        Assert.AreEqual(18, bankY.Length);
        Assert.AreEqual("1.20", bankY[1]);
        Assert.IsTrue(bankY.Skip(2).Take(15).All(string.IsNullOrEmpty));
        Assert.AreEqual("2026-12-04", bankY[17]);
    }
}
