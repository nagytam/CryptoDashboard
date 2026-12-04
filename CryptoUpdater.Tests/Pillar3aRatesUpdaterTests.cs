using CryptoUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class Pillar3aRatesUpdaterTests
{
    [TestMethod]
    public void Parse_ReadsTheDayAndEachProviderRate_SkippingTheHeaderAndOtherRows()
    {
        var html = "<table><tbody>" +
                   "<tr><td><strong>Anbieter</strong></td><td><strong>Zinssatz am 1.11.2026</strong></td></tr>" +
                   "<tr><td class=\"xl84\">CA next bank CRÉDIT AGRICOLE</td><td class=\"xl87\">0.650%</td><td>n.a.</td></tr>" +
                   "<tr><td>Tellco<span>&nbsp;</span></td><td>0.650%</td></tr>" +
                   "<tr><td>Spar &amp; Leihkasse</td><td>0.100%</td></tr>" +
                   "<tr><td>Broken</td><td>n.a.</td></tr>" +
                   "</tbody></table>";

        var (asOf, offers) = Pillar3aRatesUpdater.Parse(html);

        Assert.AreEqual(new DateOnly(2026, 11, 1), asOf);
        CollectionAssert.AreEqual(
            new[] { "CA next bank CRÉDIT AGRICOLE", "Tellco", "Spar & Leihkasse" },
            offers.Select(offer => offer.Provider).ToArray());
        Assert.AreEqual(0.65m, offers[0].RatePercent);
    }

    [TestMethod]
    public void Parse_WithoutTheDate_Throws()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Pillar3aRatesUpdater.Parse("<table><tr><td>Tellco</td><td>0.65%</td></tr></table>"));
    }
}
