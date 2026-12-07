using CryptoUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class SaronMortgageOfferingsUpdaterTests
{
    // The page lists the SARON offers as "name rate %" text, in a section after the heading, with the date in "Stand".
    private const string Page =
        "<html><head><script>var x = 'Die besten 10 SARON-Hypothekarzinss&auml;tze';</script></head><body>" +
        "<p>Stand 07.12.2026</p>" +
        "<h2>Die besten 10 Festzins-Hypothekarzinss&auml;tze mit 10-Jahre-Laufzeit</h2>" +
        "<p>GKB Minergie 1.450 %</p>" +
        "<h2>Die besten 10 SARON-Hypothekarzinss&auml;tze</h2>" +
        "<div>SARON APPKB / SARON 5 Jahre / Geldmarkt-Hypothek flex 0.900 % Cr&eacute;dit Agricole next bank / SARON 2 Jahre 1.000 % " +
        "PostFinance / SARON 3 Jahre 1.000 % Migros Bank / SARON 1.100 % GLKB Rollover 1.390 %</div>" +
        "<h3>Pers&ouml;nlichen Hypothekenvergleich</h3></body></html>";

    [TestMethod]
    public void Parse_ReadsTheDayAndEachSaronOffer_SplittingTheProviderAndTheProduct()
    {
        var (asOf, offers) = SaronMortgageOfferingsUpdater.Parse(Page);

        Assert.AreEqual(new DateOnly(2026, 12, 7), asOf);
        Assert.AreEqual(5, offers.Count);

        var appkb = offers[0];
        Assert.AreEqual("APPKB", appkb.Provider);
        Assert.AreEqual("SARON 5 Jahre / Geldmarkt-Hypothek flex", appkb.Product);
        Assert.AreEqual(0.900m, appkb.RatePercent);

        Assert.AreEqual("Crédit Agricole next bank", offers[1].Provider);
        Assert.AreEqual("SARON 2 Jahre", offers[1].Product);

        Assert.AreEqual("Migros Bank", offers[3].Provider);
        Assert.AreEqual("SARON", offers[3].Product);

        Assert.AreEqual("GLKB", offers[4].Provider);
        Assert.AreEqual("Rollover", offers[4].Product);
        Assert.AreEqual(1.390m, offers[4].RatePercent);
    }

    [TestMethod]
    public void Parse_WithoutTheSaronSection_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => SaronMortgageOfferingsUpdater.Parse("<html><body>Stand 07.12.2026</body></html>"));
    }

    [TestMethod]
    public void ToLines_WritesTheHeaderAndOneRowPerOfferWithTheDay()
    {
        var (asOf, offers) = SaronMortgageOfferingsUpdater.Parse(Page);

        var lines = SaronMortgageOfferingsUpdater.ToLines(asOf, offers);

        Assert.AreEqual("Provider;Product;RatePercent;AsOf", lines[0]);
        Assert.AreEqual("APPKB;SARON 5 Jahre / Geldmarkt-Hypothek flex;0.900;2026-12-07", lines[1]);
        Assert.AreEqual(offers.Count + 1, lines.Count);
    }
}
