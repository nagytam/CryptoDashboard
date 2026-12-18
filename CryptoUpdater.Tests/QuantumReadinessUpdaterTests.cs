using System.Text.Json;
using CryptoDashboard.Domain.Quantum;
using CryptoUpdater.Market;
using CryptoUpdater.Quantum;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class QuantumReadinessUpdaterTests
{
    private static readonly DateOnly Day = new(2026, 12, 18);

    private const string Markets = """
        [
          {"id": "bitcoin", "market_cap": 896811441044.0, "market_cap_rank": 1},
          {"id": "ripple", "market_cap": null, "market_cap_rank": null},
          {"id": "not-followed", "market_cap": 5.0, "market_cap_rank": 3}
        ]
        """;

    [TestMethod]
    public void Catalog_CoversEveryCoinOfTheSupplyFeedOnce()
    {
        var symbols = QuantumReadinessCatalog.Coins.Select(coin => coin.Symbol).ToList();

        CollectionAssert.AreEquivalent(SupplyUpdater.CoinGeckoIds.Keys.ToList(), symbols);
        Assert.AreEqual(symbols.Count, symbols.Distinct().Count());
    }

    [TestMethod]
    public void Catalog_HasNoSeparatorInsideAText()
    {
        // A semicolon would split a cell, and the list separator would split an item.
        foreach (var coin in QuantumReadinessCatalog.Coins)
        {
            var texts = coin.Problems.Concat(coin.Solutions).Append(coin.Timeline).Append(coin.Signatures).Append(coin.Name).Concat(coin.Sources);
            Assert.IsTrue(texts.All(text => !text.Contains(';') && !text.Contains(" | ")), coin.Symbol);
        }
    }

    [TestMethod]
    public void Catalog_GivesAPlanOnlyWhereOneIsPublished()
    {
        var bitcoin = QuantumReadinessCatalog.Coins.Single(coin => coin.Symbol == "BTCUSDT");
        var bitcoinCash = QuantumReadinessCatalog.Coins.Single(coin => coin.Symbol == "BCHUSDT");

        Assert.AreEqual(QuantumStage.Proposed, bitcoin.Stage);
        Assert.AreEqual(QuantumStage.NoPublicPlan, bitcoinCash.Stage);
        Assert.AreEqual(0, bitcoinCash.Solutions.Count(solution => !solution.StartsWith("No ", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Row_HasTwelveCellsAndJoinsTheListsWithABar()
    {
        var coin = QuantumReadinessCatalog.Coins.Single(item => item.Symbol == "BTCUSDT");

        var row = QuantumReadinessUpdater.Row(coin, Day, new CoinMarket(896_811_441_044m, 1));

        Assert.AreEqual(12, row.Length);
        Assert.AreEqual("2026-12-18", row[0]);
        Assert.AreEqual("2026-12-18", row[1]);
        Assert.AreEqual("BTCUSDT", row[2]);
        Assert.AreEqual("Proposed", row[4]);
        Assert.IsTrue(row[6].Contains(" | "));
        Assert.AreEqual("896811441044", row[10]);
        Assert.AreEqual("1", row[11]);
    }

    [TestMethod]
    public void Row_LeavesTheMarketCellsEmptyWithoutAFigure()
    {
        var coin = QuantumReadinessCatalog.Coins.Single(item => item.Symbol == "BCHUSDT");

        var row = QuantumReadinessUpdater.Row(coin, Day, new CoinMarket(null, null));

        Assert.AreEqual("", row[10]);
        Assert.AreEqual("", row[11]);
    }

    [TestMethod]
    public void MarketFigures_ReadsTheCapAndTheRankOfTheFollowedCoinsOnly()
    {
        using var document = JsonDocument.Parse(Markets);

        var figures = QuantumReadinessUpdater.MarketFigures(document.RootElement);

        Assert.AreEqual(1, figures["BTCUSDT"].Rank);
        Assert.AreEqual(896_811_441_044m, figures["BTCUSDT"].MarketCapUsd);
        Assert.IsNull(figures["XRPUSDT"].MarketCapUsd);
        Assert.IsFalse(figures.ContainsKey("not-followed"));
    }
}
