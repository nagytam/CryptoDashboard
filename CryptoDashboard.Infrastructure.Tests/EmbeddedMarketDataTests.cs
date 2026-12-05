using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Infrastructure.Derivatives;
using CryptoDashboard.Infrastructure.Ethereum;
using CryptoDashboard.Infrastructure.Mempool;
using CryptoDashboard.Infrastructure.Security;
using CryptoDashboard.Infrastructure.Sentiment;
using CryptoDashboard.Infrastructure.Stablecoins;
using CryptoDashboard.Infrastructure.Supply;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedMarketDataTests
{
    [TestMethod]
    public void BitcoinMempool_HasOrderedSnapshotsWithFees()
    {
        var days = new EmbeddedBitcoinMempool().History;

        Assert.IsTrue(days.Count > 0);
        Assert.IsTrue(days.Zip(days.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(days[^1].FastestFeeSatVb >= 1m);
        Assert.IsTrue(days[^1].LightningCapacityBtc > 0m);
    }

    [TestMethod]
    public void Ethereum_HasOrderedDaysWithTransactions()
    {
        var days = new EmbeddedEthereumNetwork().History;

        Assert.IsTrue(days.Count > 0);
        Assert.IsTrue(days.Zip(days.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(days.Any(day => day.Transactions > 0m));
    }

    [TestMethod]
    public void CoinSupply_HasEveryFollowedCoinOnTheLatestDay()
    {
        var history = new EmbeddedCoinSupply().History;
        var latest = history[^1].Date;
        var symbols = history.Where(day => day.Date == latest).Select(day => day.Symbol).ToHashSet(StringComparer.Ordinal);

        foreach (var symbol in new[] { "BTCUSDT", "ETHUSDT", "XRPUSDT", "SOLUSDT", "ADAUSDT", "DOGEUSDT", "BCHUSDT", "DOTUSDT", "TRXUSDT", "LTCUSDT" })
        {
            Assert.IsTrue(symbols.Contains(symbol), symbol);
        }

        Assert.IsTrue(history.All(day => day.Circulating is null or > 0m));
    }

    [TestMethod]
    public void Derivatives_HasEveryMarketWithFundingAndOpenInterest()
    {
        var history = new EmbeddedDerivatives().History;

        Assert.IsTrue(history.Select(day => day.Symbol).Distinct().Count() == 10);
        Assert.IsTrue(history.Any(day => day.Symbol == "BTCUSDT" && day.FundingRate is not null && day.OpenInterestUsd is > 0m));
        Assert.IsTrue(history.All(day => day.LongShortRatio is null or > 0m));
    }

    [TestMethod]
    public void FearGreed_HasOrderedDaysInTheIndexRange()
    {
        var days = new EmbeddedFearGreedIndex().History;

        Assert.IsTrue(days.Count > 1000);
        Assert.IsTrue(days.Zip(days.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(days.All(day => day.Value is >= 0 and <= 100));
    }

    [TestMethod]
    public void Stablecoins_HaveATotalHistoryAndTheLargestCoins()
    {
        var stablecoins = new EmbeddedStablecoins();

        Assert.IsTrue(stablecoins.TotalHistory.Count > 1000);
        Assert.IsTrue(stablecoins.TotalHistory.Zip(stablecoins.TotalHistory.Skip(1)).All(pair => pair.First.Date < pair.Second.Date));
        Assert.IsTrue(stablecoins.Largest.Count > 0);
        Assert.IsTrue(stablecoins.Largest.Any(coin => coin.Symbol == "USDT"));
    }

    [TestMethod]
    public void SecurityIncidents_AreNewestFirstWithAName()
    {
        var incidents = new EmbeddedSecurityIncidents().All;

        Assert.IsTrue(incidents.Count > 1000);
        Assert.IsTrue(incidents.Zip(incidents.Skip(1)).All(pair => pair.First.Date >= pair.Second.Date));
        Assert.IsTrue(incidents.All(incident => incident.Name.Length > 0));
    }
}
