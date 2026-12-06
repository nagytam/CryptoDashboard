using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class HoldingKindTests
{
    private static Holding Custom(HoldingKind kind = HoldingKind.Fund, string? name = "Index fund", decimal? manualPrice = 10m) =>
        new(Guid.NewGuid(), "", 2m, null, null, null, Kind: kind, Name: name, ManualPrice: manualPrice);

    [TestMethod]
    public void AHoldingWithoutASymbolIsCustom_AndOneWithASymbolIsNot()
    {
        Assert.IsTrue(Custom().IsCustom);
        Assert.IsFalse(new Holding(Guid.NewGuid(), "NESN.SW", 2m, null, null, null, Kind: HoldingKind.Stock).IsCustom);
    }

    [TestMethod]
    public void ACustomFundNeedsANameAndAManualPrice()
    {
        Assert.AreEqual(0, HoldingRules.Check(Custom()).Count);
        CollectionAssert.AreEqual(new[] { HoldingProblem.NameMissing }, HoldingRules.Check(Custom(name: " ")).ToArray());
        CollectionAssert.AreEqual(new[] { HoldingProblem.ManualPriceMissing }, HoldingRules.Check(Custom(manualPrice: null)).ToArray());
        CollectionAssert.AreEqual(new[] { HoldingProblem.ManualPriceNegative }, HoldingRules.Check(Custom(manualPrice: -1m)).ToArray());
    }

    [TestMethod]
    public void ACustomFundMayBeWorthNothing()
    {
        Assert.AreEqual(0, HoldingRules.Check(Custom(manualPrice: 0m)).Count);
    }

    [TestMethod]
    public void ACustomNameIsLimitedInLength()
    {
        var name = new string('n', HoldingRules.MaxLabelLength + 1);

        CollectionAssert.AreEqual(new[] { HoldingProblem.NameTooLong }, HoldingRules.Check(Custom(name: name)).ToArray());
    }

    [TestMethod]
    public void ACoinCannotBeEnteredByHand()
    {
        CollectionAssert.Contains(HoldingRules.Check(Custom(kind: HoldingKind.Coin)).ToArray(), HoldingProblem.SymbolMissing);
    }

    [TestMethod]
    public void AFeedHoldingWithoutASymbolIsStillRefused()
    {
        var holding = new Holding(Guid.NewGuid(), " ", 2m, null, null, null, Kind: HoldingKind.Stock);

        Assert.IsTrue(holding.IsCustom, "a blank symbol is no symbol");
        Assert.IsTrue(HoldingRules.Check(holding).Contains(HoldingProblem.NameMissing));
    }

    [TestMethod]
    public void PriceKey_IsTheSymbolForAFeedHolding_AndTheIdForACustomOne()
    {
        var custom = Custom();
        var stock = new Holding(Guid.NewGuid(), "NESN.SW", 2m, null, null, null, Kind: HoldingKind.Stock);

        Assert.AreEqual("NESN.SW", HoldingRules.PriceKey(stock));
        Assert.AreEqual("custom:" + custom.Id.ToString("N"), HoldingRules.PriceKey(custom));
    }

    [TestMethod]
    public void Value_PricesACustomHoldingByItsKey()
    {
        var custom = Custom(manualPrice: 10m);
        var prices = new Dictionary<string, HoldingPrice>
        {
            [HoldingRules.PriceKey(custom)] = new(10m, null, IsManual: true),
        };

        var lines = PortfolioValuation.Value([custom], prices, asOf: null);

        Assert.AreEqual(HoldingStatus.Priced, lines.Single().Status);
        Assert.AreEqual(20m, PortfolioValuation.Summarise(lines).Value);
    }

    [TestMethod]
    public void IsSameHolding_TellsAStockFromACustomHoldingOfTheSameName()
    {
        var feed = new Holding(Guid.NewGuid(), "NESN.SW", 2m, null, null, null, Kind: HoldingKind.Stock);
        var typed = new Holding(Guid.NewGuid(), "", 2m, null, null, null, Kind: HoldingKind.Stock, Name: "NESN.SW", ManualPrice: 1m);

        Assert.IsFalse(HoldingRules.IsSameHolding(feed, typed));
        Assert.IsTrue(HoldingRules.IsSameHolding(feed, feed with { Id = Guid.NewGuid() }));
    }
}
