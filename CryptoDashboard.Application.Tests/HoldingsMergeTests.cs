using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsMergeTests
{
    private static Holding Held(string symbol, decimal amount) =>
        new(Guid.NewGuid(), symbol, amount, new DateOnly(2025, 1, 2), 40000m, "note");

    [TestMethod]
    public void Merge_AddsIncomingHoldingsToTheCurrentOnes()
    {
        var current = new[] { Held("BTCUSDT", 1m) };
        var incoming = new[] { Held("ETHUSDT", 2m) };

        var result = HoldingsMerge.Merge(current, incoming, replace: false);

        Assert.AreEqual(2, result.Holdings.Count);
        Assert.AreEqual(1, result.Added);
        Assert.AreEqual(0, result.Skipped);
    }

    [TestMethod]
    public void Merge_SkipsAHoldingThatIsAlreadyHeld_SoAnImportRunTwiceDoesNotDouble()
    {
        var existing = Held("BTCUSDT", 1m);
        // Same position, new id: the import gives every holding a fresh id, so the rule compares the content.
        var incoming = existing with { Id = Guid.NewGuid() };

        var result = HoldingsMerge.Merge([existing], [incoming], replace: false);

        Assert.AreEqual(1, result.Holdings.Count);
        Assert.AreEqual(0, result.Added);
        Assert.AreEqual(1, result.Skipped);
        Assert.AreEqual(existing.Id, result.Holdings[0].Id);
    }

    [TestMethod]
    public void Merge_WithReplace_DropsTheCurrentHoldings()
    {
        var current = new[] { Held("BTCUSDT", 1m), Held("SOLUSDT", 5m) };
        var incoming = new[] { Held("ETHUSDT", 2m) };

        var result = HoldingsMerge.Merge(current, incoming, replace: true);

        Assert.AreEqual(1, result.Holdings.Count);
        Assert.AreEqual("ETHUSDT", result.Holdings[0].Symbol);
        Assert.AreEqual(1, result.Added);
    }

    [TestMethod]
    public void Merge_WithReplace_CountsDuplicatesWithinTheIncomingFile()
    {
        var holding = Held("BTCUSDT", 1m);
        var incoming = new[] { holding, holding with { Id = Guid.NewGuid() } };

        var result = HoldingsMerge.Merge([], incoming, replace: true);

        Assert.AreEqual(1, result.Holdings.Count);
        Assert.AreEqual(1, result.Added);
        Assert.AreEqual(1, result.Skipped);
    }

    [TestMethod]
    public void Merge_DoesNotChangeTheCurrentList()
    {
        var current = new List<Holding> { Held("BTCUSDT", 1m) };

        HoldingsMerge.Merge(current, [Held("ETHUSDT", 2m)], replace: true);

        Assert.AreEqual(1, current.Count);
        Assert.AreEqual("BTCUSDT", current[0].Symbol);
    }
}
