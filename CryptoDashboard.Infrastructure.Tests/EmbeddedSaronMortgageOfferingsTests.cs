using CryptoDashboard.Domain.Mortgages;
using CryptoDashboard.Infrastructure.Mortgages;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedSaronMortgageOfferingsTests
{
    [TestMethod]
    public void For_EmbeddedSource_HasTheSaronOffersOfTheDay()
    {
        var offerings = new EmbeddedSaronMortgageOfferings().For(MortgageSources.Bonus.Name);

        Assert.IsNotNull(offerings);
        // The file is rewritten with the date of each hourly run, so only a floor is stable.
        Assert.IsTrue(offerings.AsOf >= new DateOnly(2026, 12, 7), $"The rates are dated {offerings.AsOf}.");
        Assert.IsTrue(offerings.Offers.Count >= 5, "The page lists the ten best SARON rates.");
        Assert.IsTrue(
            offerings.Offers.All(offer => offer.RatePercent is > 0m and < 10m),
            "Rates are percent per year.");
    }

    [TestMethod]
    public void For_UnknownSource_IsNull()
    {
        Assert.IsNull(new EmbeddedSaronMortgageOfferings().For("Unknown"));
    }

    [TestMethod]
    public void Parse_ReadsTheOffersAndSkipsBadRows()
    {
        var text = string.Join('\n',
            "Provider;Product;RatePercent;AsOf",
            "PostFinance;SARON 3 Jahre;1.000;2026-12-07",
            "Broken;SARON;n.a.;2026-12-07",
            "Migros Bank;SARON;1.100;2026-12-07");

        var offerings = EmbeddedSaronMortgageOfferings.Parse(new StringReader(text));

        Assert.IsNotNull(offerings);
        Assert.AreEqual(new DateOnly(2026, 12, 7), offerings.AsOf);
        CollectionAssert.AreEqual(new[] { "PostFinance", "Migros Bank" }, offerings.Offers.Select(offer => offer.Provider).ToArray());
        Assert.AreEqual(1.000m, offerings.Offers[0].RatePercent);
    }
}
