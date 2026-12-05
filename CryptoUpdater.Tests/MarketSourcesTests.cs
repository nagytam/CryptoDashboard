using System.Text.Json;
using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class MarketSourcesTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    [TestMethod]
    public void Options_RowValuesTheOpenInterestAtThePriceOfTheUnderlyingAndTakesTheVolumeInDollars()
    {
        var book = Json("""
            [
              {"instrument_name":"BTC-18DEC26-50000-C","open_interest":10,"volume_usd":1000,"underlying_price":60000,"mark_iv":60},
              {"instrument_name":"BTC-18DEC26-50000-P","open_interest":5,"volume_usd":500,"underlying_price":60000,"mark_iv":62},
              {"instrument_name":"BTC-PERPETUAL","open_interest":99,"volume_usd":99999,"underlying_price":60000,"mark_iv":0}
            ]
            """);

        var row = OptionsUpdater.Row(Today, "BTC", book);

        // Calls: 10 * 60,000; puts: 5 * 60,000; the perpetual is not an option and is skipped.
        CollectionAssert.AreEqual(
            new[] { "2026-12-05", "BTC", "60000", "600000", "300000", "1000", "500", "61" },
            row);
    }

    [TestMethod]
    public void Options_ARowWithoutAnyOptionHasNoVolatility()
    {
        var row = OptionsUpdater.Row(Today, "ETH", Json("[]"));

        Assert.AreEqual("", row[7]);
        Assert.AreEqual("0", row[2]);
    }

    [TestMethod]
    public void Solana_RowComputesTheRateOverTheSamplesAndCountsTheValidators()
    {
        var epoch = Json("""{"epoch":1105,"absoluteSlot":477739751,"transactionCount":569826777922}""");
        var samples = Json("""[{"numNonVoteTransactions":60000,"samplePeriodSecs":60},{"numNonVoteTransactions":30000,"samplePeriodSecs":60}]""");
        var supply = Json("""{"total":638710254388588289,"circulating":593002360811503914}""");
        var votes = Json("""{"current":[{},{}],"delinquent":[{}]}""");

        var row = SolanaUpdater.Row(Today, epoch, samples, supply, votes);

        CollectionAssert.AreEqual(
            new[] { "2026-12-05", "1105", "477739751", "569826777922", "750", "638710254.388588289", "593002360.811503914", "3" },
            row);
    }

    [TestMethod]
    public void ChainTvl_RowsSkipTodayAndZeroValues()
    {
        // 2026-12-04 and 2026-12-05 in Unix seconds (UTC midnight); the zero value is skipped.
        var history = Json("""[{"date":1796342400,"tvl":12.5},{"date":1796428800,"tvl":0},{"date":1796515200,"tvl":99}]""");

        var rows = ChainTvlUpdater.Rows("Solana", history, Today).ToList();

        Assert.AreEqual(1, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-04", "Solana", "12.5" }, rows[0]);
    }

    [TestMethod]
    public void Etf_RowsTakeTheCloseAndVolumeOfEachDayBeforeToday()
    {
        var data = Json("""[{"t":"2026-12-03","c":30.5,"v":1000},{"t":"2026-12-04","c":31,"v":2000},{"t":"2026-12-05","c":32,"v":3000}]""");

        var rows = EtfUpdater.Rows("IBIT", data, Today).ToList();

        Assert.AreEqual(2, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-03", "IBIT", "30.5", "1000" }, rows[0]);
        CollectionAssert.AreEqual(new[] { "2026-12-04", "IBIT", "31", "2000" }, rows[1]);
    }
}
