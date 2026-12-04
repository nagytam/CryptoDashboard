using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Infrastructure.Pillar3a;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedPillar3aAccountsTests
{
    [TestMethod]
    public void For_EmbeddedSource_HasOneOfferPerProviderOnTheRatesDay()
    {
        var rates = new EmbeddedPillar3aAccounts().For(Pillar3aSources.VermogensZentrum.Name);

        Assert.IsNotNull(rates);
        Assert.AreEqual(new DateOnly(2026, 11, 1), rates.AsOf);
        Assert.AreEqual(59, rates.Offers.Count);
        Assert.AreEqual(rates.Offers.Count, rates.Offers.Select(offer => offer.Provider).Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(rates.Offers.All(offer => offer.RatePercent >= 0m && offer.RatePercent < 2m), "Rates are percent per year.");
    }

    [TestMethod]
    public void For_UnknownSource_IsNull()
    {
        Assert.IsNull(new EmbeddedPillar3aAccounts().For("Nope"));
    }

    [TestMethod]
    public void Parse_ReadsProvidersAndTheDayOfTheFirstRow_SkippingBadRows()
    {
        var text = "Provider;RatePercent;AsOf\n" +
                   "Tellco;0.65;2026-11-01\n" +
                   "\n" +
                   "Broken;n.a.;2026-11-01\n" +
                   "Generali;0;2026-11-01\n";

        var rates = EmbeddedPillar3aAccounts.Parse(new StringReader(text));

        Assert.IsNotNull(rates);
        Assert.AreEqual(new DateOnly(2026, 11, 1), rates.AsOf);
        CollectionAssert.AreEqual(new[] { "Tellco", "Generali" }, rates.Offers.Select(offer => offer.Provider).ToArray());
        Assert.AreEqual(0.65m, rates.Offers[0].RatePercent);
    }

    [TestMethod]
    public void Parse_WithoutRows_IsNull()
    {
        Assert.IsNull(EmbeddedPillar3aAccounts.Parse(new StringReader("Provider;RatePercent;AsOf\n")));
    }
}
