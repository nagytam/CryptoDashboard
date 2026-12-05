using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Domain.Energy;
using CryptoDashboard.Domain.Mempool;
using CryptoDashboard.Domain.Sentiment;
using CryptoDashboard.Domain.Stablecoins;
using CryptoDashboard.Domain.Supply;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class NetworkMetricsTests
{
    [TestMethod]
    public void FearGreed_ClassifiesEachBandAtItsEdges()
    {
        Assert.AreEqual(FearGreedLevel.ExtremeFear, FearGreedClassifier.Classify(0));
        Assert.AreEqual(FearGreedLevel.ExtremeFear, FearGreedClassifier.Classify(24));
        Assert.AreEqual(FearGreedLevel.Fear, FearGreedClassifier.Classify(25));
        Assert.AreEqual(FearGreedLevel.Fear, FearGreedClassifier.Classify(44));
        Assert.AreEqual(FearGreedLevel.Neutral, FearGreedClassifier.Classify(45));
        Assert.AreEqual(FearGreedLevel.Neutral, FearGreedClassifier.Classify(54));
        Assert.AreEqual(FearGreedLevel.Greed, FearGreedClassifier.Classify(55));
        Assert.AreEqual(FearGreedLevel.Greed, FearGreedClassifier.Classify(74));
        Assert.AreEqual(FearGreedLevel.ExtremeGreed, FearGreedClassifier.Classify(75));
        Assert.AreEqual(FearGreedLevel.ExtremeGreed, FearGreedClassifier.Classify(100));
    }

    [TestMethod]
    public void BitcoinEnergy_TurnsHashRateAndEfficiencyIntoPower()
    {
        // 1e9 TH/s at 25 J/TH is 25 GW, which is 600 GWh a day and 219 TWh a year.
        Assert.AreEqual(25m, BitcoinEnergyEstimate.PowerGigawatts(1_000_000_000m, 25m));
        Assert.AreEqual(600m, BitcoinEnergyEstimate.DailyGigawattHours(1_000_000_000m, 25m));
        Assert.AreEqual(219m, BitcoinEnergyEstimate.AnnualTerawattHours(1_000_000_000m, 25m));
    }

    [TestMethod]
    public void Funding_IsAnnualizedWithThreeSettlementsADay()
    {
        var day = new DerivativesDay(new DateOnly(2026, 12, 4), "BTCUSDT", 0.0001m, null, null);

        Assert.AreEqual(0.1095m, day.AnnualizedFunding);
        Assert.IsNull(new DerivativesDay(new DateOnly(2026, 12, 4), "BTCUSDT", null, null, null).AnnualizedFunding);
    }

    [TestMethod]
    public void DerivativesMetrics_ReadTheMatchingField()
    {
        var day = new DerivativesDay(new DateOnly(2026, 12, 4), "ETHUSDT", 0.00005m, 1_500_000_000m, 1.2m);

        Assert.AreEqual(1_500_000_000m, DerivativesMetrics.ValueOf(day, DerivativesMetric.OpenInterest));
        Assert.AreEqual(1.2m, DerivativesMetrics.ValueOf(day, DerivativesMetric.LongShortRatio));
    }

    [TestMethod]
    public void CoinSupply_SharesOfTheCapAreNullWithoutOne()
    {
        var capped = new CoinSupplyDay(new DateOnly(2026, 12, 4), "BTCUSDT", 19_000_000m, 19_000_000m, 21_000_000m);
        var uncapped = new CoinSupplyDay(new DateOnly(2026, 12, 4), "TRXUSDT", 95_000_000_000m, 95_000_000_000m, null);

        Assert.AreEqual(19_000_000m / 21_000_000m * 100m, capped.PercentOfMax);
        Assert.IsNull(uncapped.PercentOfMax);
    }

    [TestMethod]
    public void Stablecoin_PegDeviationIsThePriceMinusOne()
    {
        var coin = new StablecoinSnapshot(new DateOnly(2026, 12, 4), "USDT", "Tether", 170_000_000_000m, 0.999m);

        Assert.AreEqual(-0.001m, coin.PegDeviation);
        Assert.IsNull(new StablecoinSnapshot(new DateOnly(2026, 12, 4), "XYZ", "Xyz", null, null).PegDeviation);
    }

    [TestMethod]
    public void MempoolMetrics_ReadTheMatchingField()
    {
        var day = new BitcoinMempoolDay(new DateOnly(2026, 12, 4), 5m, 4m, 3m, 1m, 80_000m, 30m, 16_000m, 32_000m, 3_800m);

        Assert.AreEqual(5m, MempoolMetrics.ValueOf(day, MempoolMetric.FastestFee));
        Assert.AreEqual(3m, MempoolMetrics.ValueOf(day, MempoolMetric.HourFee));
        Assert.AreEqual(3_800m, MempoolMetrics.ValueOf(day, MempoolMetric.LightningCapacity));
    }
}
