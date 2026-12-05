using CryptoDashboard.Domain.Chains;
using CryptoDashboard.Domain.Derivatives;
using CryptoDashboard.Domain.Etf;
using CryptoDashboard.Domain.Mining;
using CryptoDashboard.Domain.Network;
using CryptoDashboard.Domain.Solana;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class MarketPagesTests
{
    private static readonly DateOnly Reference = new(2024, 4, 20);

    [TestMethod]
    public void MinerEconomics_ElectricityOfATerahashAtTwentyFiveJoulesIsPointSixKilowattHours()
    {
        Assert.AreEqual(0.6m, MinerEconomics.KilowattHoursPerThsDay(25m));
        Assert.AreEqual(0.03m, MinerEconomics.ElectricityUsdPerThsDay(25m, 0.05m));
    }

    [TestMethod]
    public void MinerEconomics_SubsidyAtTheFourthHalvingIsThreeAndAQuarterBitcoinOnEveryBlock()
    {
        // Block 840,000 is the first block of the fourth halving: 3.125 BTC for each of the 144 blocks of a day.
        Assert.AreEqual(450m, MinerEconomics.SubsidyBtcPerDay(Reference));
    }

    [TestMethod]
    public void MinerEconomics_HashPriceIsTheRevenueOfTheDayPerTerahash()
    {
        // 450 BTC at 60,000 USD plus 1,000 USD of fees, over a hash rate of 1,000 TH/s.
        var price = MinerEconomics.HashPrice(Reference, 1_000m, 1_000m, 60_000m);

        Assert.AreEqual(27_001m, price);
    }

    [TestMethod]
    public void MinerEconomics_HashPriceIsMissingWhenAFigureIs()
    {
        Assert.IsNull(MinerEconomics.HashPrice(Reference, null, 1_000m, 60_000m));
        Assert.IsNull(MinerEconomics.HashPrice(Reference, 0m, 1_000m, 60_000m));
        Assert.IsNull(MinerEconomics.HashPrice(Reference, 1_000m, null, 60_000m));
        Assert.IsNull(MinerEconomics.HashPrice(Reference, 1_000m, 1_000m, null));
    }

    [TestMethod]
    public void MinerEconomics_MachineLosesMoneyWhenThePoolFeeAndElectricityExceedTheRevenue()
    {
        // A hash price of 0.03 a day: 100 TH/s earns 3.00, the pool keeps 2%, the electricity costs 3.00.
        var day = MinerEconomics.Machine(0.03m, 100m, 25m, 0.05m, 0.02m);

        Assert.AreEqual(2.94m, day.RevenueUsd);
        Assert.AreEqual(3.00m, day.ElectricityUsd);
        Assert.AreEqual(-0.06m, day.ProfitUsd);
    }

    [TestMethod]
    public void MinerEconomics_BreakEvenPriceIsTheBitcoinPriceThatPaysOnlyTheElectricity()
    {
        // 450 BTC of subsidy and no fees a day, over 1,000 TH/s, with electricity of 0.03 per TH/s: 0.03 * 1000 / 450.
        var price = MinerEconomics.BreakEvenBtcPrice(0.03m, 1_000m, Reference, 0m, 60_000m);

        Assert.AreEqual(30m / 450m, price);
    }

    [TestMethod]
    public void OptionInstrument_ReadsTheExpiryStrikeAndType()
    {
        var option = OptionInstrument.Parse("BTC-9DEC26-41000-P");

        Assert.IsNotNull(option);
        Assert.AreEqual("BTC", option.Currency);
        Assert.AreEqual(new DateOnly(2026, 12, 9), option.Expiry);
        Assert.AreEqual(41000m, option.Strike);
        Assert.IsFalse(option.IsCall);
    }

    [TestMethod]
    public void OptionInstrument_RejectsNamesThatAreNotOptions()
    {
        Assert.IsNull(OptionInstrument.Parse("BTC-PERPETUAL"));
        Assert.IsNull(OptionInstrument.Parse("BTC-31FEB26-41000-C"));
        Assert.IsNull(OptionInstrument.Parse("BTC-9DEC26-41000-X"));
    }

    [TestMethod]
    public void OptionsMarket_ThirtyDayVolatilityUsesTheExpiryNearestThirtyDaysAndTheStrikeNearestThePrice()
    {
        var today = new DateOnly(2026, 12, 5);
        var quotes = new List<OptionQuote>
        {
            // Four days out: too close to count.
            new(new OptionInstrument("BTC", new DateOnly(2026, 12, 9), 50_000m, true), 90m, 50_000m),
            // Thirty days out: the expiry used. The strike nearest 50,000 is 50,000; its call and put average to 60.
            new(new OptionInstrument("BTC", new DateOnly(2027, 1, 4), 50_000m, true), 62m, 50_000m),
            new(new OptionInstrument("BTC", new DateOnly(2027, 1, 4), 50_000m, false), 58m, 50_000m),
            new(new OptionInstrument("BTC", new DateOnly(2027, 1, 4), 45_000m, true), 99m, 50_000m),
            // Fifty-eight days out: further from 30.
            new(new OptionInstrument("BTC", new DateOnly(2027, 2, 1), 50_000m, true), 10m, 50_000m),
        };

        Assert.AreEqual(60m, OptionsMarket.ThirtyDayAtmVolatility(quotes, today, 50_000m));
        Assert.IsNull(OptionsMarket.ThirtyDayAtmVolatility([], today, 50_000m));
    }

    [TestMethod]
    public void OptionsDay_PutCallRatioIsNullWithoutCalls()
    {
        var day = new OptionsDay(Reference, "BTC", 60_000m, 0m, 5m, 0m, 0m, null);
        var balanced = new OptionsDay(Reference, "BTC", 60_000m, 4m, 6m, 0m, 0m, 50m);

        Assert.IsNull(day.PutCallOpenInterestRatio);
        Assert.AreEqual(1.5m, balanced.PutCallOpenInterestRatio);
        Assert.AreEqual(10m, balanced.TotalOpenInterestUsd);
    }

    [TestMethod]
    public void SolanaStatistics_DailyTransactionsAreTheIncreaseFromTheDayBefore()
    {
        var days = new List<SolanaDay>
        {
            Day(new DateOnly(2026, 12, 1), 1_000),
            Day(new DateOnly(2026, 12, 2), 1_500),
            Day(new DateOnly(2026, 12, 4), 2_000), // a gap: no value for the 4th
            Day(new DateOnly(2026, 12, 5), 2_300),
        };

        var daily = SolanaStatistics.DailyTransactions(days);

        CollectionAssert.AreEqual(
            new[] { (new DateOnly(2026, 12, 2), 500L), (new DateOnly(2026, 12, 5), 300L) },
            daily.ToArray());
    }

    [TestMethod]
    public void ChainTvlRanking_RanksByTheLatestValueWithChangesAndShares()
    {
        var latest = new DateOnly(2026, 12, 4);
        var rows = new List<ChainTvlDay>
        {
            new(latest.AddDays(-30), "Ethereum", 50m),
            new(latest.AddDays(-7), "Ethereum", 80m),
            new(latest, "Ethereum", 100m),
            new(latest.AddDays(-30), "Solana", 10m),
            new(latest, "Solana", 25m),
            new(latest, "Empty", 0m),
        };

        var ranking = ChainTvlRanking.Latest(rows);

        Assert.AreEqual(2, ranking.Count);
        Assert.AreEqual("Ethereum", ranking[0].Chain);
        Assert.AreEqual(100m, ranking[0].Tvl);
        Assert.AreEqual(25m, ranking[0].Change7d, "from 80 a week before");
        Assert.AreEqual(100m, ranking[0].Change30d, "from 50 a month before");
        Assert.AreEqual(0.8m, ranking[0].Share);
        Assert.IsNull(ranking[1].Change7d, "Solana has no value a week before");
        Assert.AreEqual(150m, ranking[1].Change30d, "from 10 a month before");
    }

    [TestMethod]
    public void SpotBitcoinEtfs_DollarVolumeAndDailyChangeAreComputedFromTheRows()
    {
        var day1 = new DateOnly(2026, 12, 3);
        var day2 = new DateOnly(2026, 12, 4);
        var rows = new List<SpotBitcoinEtfDay>
        {
            new(day1, "IBIT", 30m, 1_000m),
            new(day1, "FBTC", 40m, 500m),
            new(day2, "IBIT", 33m, 2_000m),
            new(day2, "FBTC", 40m, 500m),
        };

        var totals = SpotBitcoinEtfMetrics.TotalDollarVolume(rows);

        Assert.AreEqual(2, totals.Count);
        Assert.AreEqual(30_000m + 20_000m, totals[0].DollarVolume);
        Assert.AreEqual(66_000m + 20_000m, totals[1].DollarVolume);
        Assert.AreEqual(10m, SpotBitcoinEtfMetrics.DailyChange(rows.Where(row => row.Ticker == "IBIT").ToList()));
        Assert.IsNull(SpotBitcoinEtfMetrics.DailyChange([rows[0]]));
    }

    private static SolanaDay Day(DateOnly date, long transactions) =>
        new(date, 1, 1, transactions, 0m, 0m, 0m, 0);
}
