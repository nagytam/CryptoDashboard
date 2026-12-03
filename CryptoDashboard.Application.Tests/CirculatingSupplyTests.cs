using CryptoDashboard.Application.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class CirculatingSupplyTests
{
    [TestMethod]
    public void Every_figure_has_a_source_and_a_positive_supply()
    {
        foreach (var (symbol, figure) in CirculatingSupply.Default)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(figure.Source), $"{symbol} has no source");
            Assert.IsTrue(figure.Supply > 0, $"{symbol} has no supply");
        }
    }

    [TestMethod]
    public void Quantities_hold_the_same_supply_as_each_figure()
    {
        Assert.AreEqual(CirculatingSupply.Default.Count, CirculatingSupply.Quantities.Count);
        foreach (var (symbol, figure) in CirculatingSupply.Default)
        {
            Assert.AreEqual(figure.Supply, CirculatingSupply.Quantities[symbol]);
        }
    }

    [TestMethod]
    public void A_figure_is_not_reported_within_the_age_limit()
    {
        var asOf = CirculatingSupply.Default["BTCUSDT"].AsOf;

        CollectionAssert.DoesNotContain(
            CirculatingSupply.Outdated(asOf.AddDays(CirculatingSupply.MaxAgeDays)).ToList(),
            "BTCUSDT");
    }

    [TestMethod]
    public void A_figure_older_than_the_age_limit_is_reported()
    {
        var asOf = CirculatingSupply.Default["BTCUSDT"].AsOf;

        CollectionAssert.Contains(
            CirculatingSupply.Outdated(asOf.AddDays(CirculatingSupply.MaxAgeDays + 1)).ToList(),
            "BTCUSDT");
    }

    [TestMethod]
    public void Every_figure_is_reported_when_all_of_them_are_older_than_the_limit()
    {
        var outdated = CirculatingSupply.Outdated(new DateOnly(2100, 1, 1));

        Assert.AreEqual(CirculatingSupply.Default.Count, outdated.Count);
    }
}
