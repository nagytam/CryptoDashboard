using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Infrastructure.StockIndices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedStockIndicesTests
{
    private static IReadOnlyList<CryptoDashboard.Domain.StockIndices.StockIndexLevel> Levels => new EmbeddedStockIndices().Latest;

    [TestMethod]
    public void Levels_HaveOneEntryPerIndexInCatalogOrder()
    {
        var codes = Levels.Select(level => level.Index.Code).ToArray();

        Assert.AreEqual(StockIndexCatalog.All.Count, codes.Length);
        CollectionAssert.AreEqual(StockIndexCatalog.All.Select(index => index.Code).ToArray(), codes);
    }

    [TestMethod]
    public void Levels_ArePositiveAndDatedWithAPreviousClose()
    {
        foreach (var level in Levels)
        {
            Assert.IsTrue(level.Close > 0m, level.Index.Code);
            Assert.AreNotEqual(default, level.Date, level.Index.Code);
            Assert.IsNotNull(level.PreviousClose, level.Index.Code);
            Assert.IsTrue(level.PreviousClose > 0m, level.Index.Code);
        }
    }

    [TestMethod]
    public void History_HasTheWholeOrderedHistoryOfEachLevel()
    {
        var history = new EmbeddedStockIndices().History;

        CollectionAssert.AreEquivalent(Levels.Select(level => level.Index.Code).ToArray(), history.Keys.ToArray());
        foreach (var level in Levels)
        {
            var candles = history[level.Index.Code];
            Assert.IsTrue(candles.Count > 1, level.Index.Code);
            Assert.AreEqual(level.Date, candles[^1].Date, level.Index.Code);
            Assert.AreEqual(level.Close, candles[^1].Close, level.Index.Code);
            for (var i = 1; i < candles.Count; i++)
            {
                Assert.IsTrue(candles[i - 1].Date < candles[i].Date, level.Index.Code);
            }
        }
    }

    [TestMethod]
    public void Levels_ChangesAreModest()
    {
        // A one-day move of more than 25 % in a major index is a data error, not a market move.
        foreach (var change in Levels.Select(level => level.ChangePercent))
        {
            Assert.IsNotNull(change);
            Assert.IsTrue(Math.Abs(change.Value) < 25m, change.Value.ToString());
        }
    }
}
