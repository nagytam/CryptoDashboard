using System.Text.Json;
using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class MarketUpdaterTests
{
    private static readonly DateOnly Today = new(2026, 12, 5);

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    [TestMethod]
    public void Mempool_ConvertsTheSizeToMegabytesAndTheCapacityToBitcoin()
    {
        var fees = Json("""{"fastestFee":5,"halfHourFee":4,"hourFee":3,"economyFee":1,"minimumFee":1}""");
        var mempool = Json("""{"count":80000,"vsize":30000000}""");
        var lightning = Json("""{"node_count":16000,"channel_count":32000,"total_capacity":380000000000}""");

        var row = MempoolUpdater.Row(Today, fees, mempool, lightning);

        CollectionAssert.AreEqual(
            new[] { "2026-12-05", "5", "4", "3", "1", "80000", "30", "16000", "32000", "3800" },
            row);
    }

    [TestMethod]
    public void Ethereum_ConvertsTheBaseFeeToGwei_AndSkipsTodayInTheChart()
    {
        var stats = Json("""{"gas_prices":{"slow":0.5,"average":0.9,"fast":2.3}}""");
        var blocks = Json("""{"items":[{"base_fee_per_gas":"820656956"}]}""");
        var chart = Json("""{"chart_data":[{"date":"2026-12-04","transactions_count":2168464},{"date":"2026-12-05","transactions_count":10}]}""");

        var today = EthereumUpdater.TodayRow(Today, stats, blocks);
        var rows = EthereumUpdater.ChartRows(chart, Today).ToList();

        Assert.AreEqual("0.820656956", today[5]);
        Assert.AreEqual("0.9", today[3]);
        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual("2026-12-04", rows[0][0]);
        Assert.AreEqual("2168464", rows[0][1]);
    }

    [TestMethod]
    public void Supply_MapsCoinGeckoIdsToSymbolsAndLeavesAnUnknownMaxEmpty()
    {
        var markets = Json("""
            [{"id":"bitcoin","circulating_supply":19000000,"total_supply":19000000,"max_supply":21000000},
             {"id":"ethereum","circulating_supply":120000000,"total_supply":120000000,"max_supply":null},
             {"id":"not-followed","circulating_supply":1,"total_supply":1,"max_supply":1}]
            """);

        var rows = SupplyUpdater.Rows(Today, markets).ToList();

        Assert.AreEqual(2, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-05", "BTCUSDT", "19000000", "19000000", "21000000" }, rows[0]);
        CollectionAssert.AreEqual(new[] { "2026-12-05", "ETHUSDT", "120000000", "120000000", "" }, rows[1]);
    }

    [TestMethod]
    public void Funding_AveragesEachDayAndDropsTodayAndTheTruncatedOldestDay()
    {
        var entries = new List<(DateTime Time, decimal Rate)>
        {
            (new DateTime(2026, 12, 2, 0, 0, 0, DateTimeKind.Utc), 0.0001m),
            (new DateTime(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc), 0.0003m),
            (new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc), -0.0002m),
            (new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc), 0.0005m),
        };

        var rows = DerivativesUpdater.FundingRows("BTCUSDT", entries, Today, dropOldestDay: true).ToList();

        // 2026-12-02 is the oldest day of a truncated list, so it is left out; today is left out too.
        CollectionAssert.AreEqual(new[] { "2026-12-03", "BTCUSDT", "-0.0002", "", "" }, rows.Single());
    }

    [TestMethod]
    public void OpenInterest_SkipsToday()
    {
        var openInterest = Json("""
            [{"sumOpenInterestValue":"6255336159.1468","timestamp":1796342400000},
             {"sumOpenInterestValue":"5296489711.8948","timestamp":1796428800000}]
            """);

        var rows = DerivativesUpdater.OpenInterestRows("BTCUSDT", openInterest, new DateOnly(2026, 12, 5)).ToList();

        Assert.AreEqual(1, rows.Count);
        Assert.AreEqual("2026-12-04", rows[0][0]);
    }

    [TestMethod]
    public void Sentiment_ReadsTheTimestampAsTheUtcDay()
    {
        var index = Json("""{"data":[{"value":"9","timestamp":"1796428800"},{"value":"6","timestamp":"1796342400"},{"value":"200","timestamp":"1796256000"}]}""");

        var rows = SentimentUpdater.Rows(index);

        Assert.AreEqual(2, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-04", "6" }, rows[0]);
        CollectionAssert.AreEqual(new[] { "2026-12-05", "9" }, rows[1]);
    }

    [TestMethod]
    public void Stablecoins_TopListIsByValueAndTakesTen()
    {
        var coins = new List<string>();
        for (var i = 0; i < 12; i++)
        {
            coins.Add($$"""{"symbol":"S{{i}}","name":"Coin {{i}}","circulating":{"peggedUSD":{{(i + 1) * 1000}}},"price":1}""");
        }

        var rows = StablecoinUpdater.TopRows(Today, Json($"{{\"peggedAssets\":[{string.Join(',', coins)}]}}")).ToList();

        Assert.AreEqual(10, rows.Count);
        Assert.AreEqual("S11", rows[0][1]);
        Assert.AreEqual("S2", rows[9][1]);
    }

    [TestMethod]
    public void Stablecoins_TotalsSkipToday()
    {
        var chart = Json("""[{"date":"1796342400","totalCirculatingUSD":{"peggedUSD":280000000000}},{"date":"1796428800","totalCirculatingUSD":{"peggedUSD":281000000000}}]""");

        var rows = StablecoinUpdater.TotalRows(chart, Today).ToList();

        Assert.AreEqual(1, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-04", "280000000000" }, rows[0]);
    }

    [TestMethod]
    public void Security_IsNewestFirstWithBlankUnknownAmountsAndJoinedChains()
    {
        var hacks = Json("""
            [{"date":1647475200,"name":"Old;Name","classification":"Governance","technique":"Flash loan","amount":820000,"chain":["Ethereum"],"returnedFunds":null},
             {"date":1796342400,"name":"New","classification":"Access Control","technique":"Key","amount":null,"chain":["Ethereum","Bitcoin"],"returnedFunds":5000}]
            """);

        var rows = SecurityUpdater.Rows(hacks);

        Assert.AreEqual("New", rows[0][1]);
        CollectionAssert.AreEqual(new[] { "2026-12-04", "New", "Access Control", "Key", "", "Ethereum,Bitcoin", "5000" }, rows[0]);
        Assert.AreEqual("Old,Name", rows[1][1]);
        Assert.AreEqual("", rows[1][6]);
    }

    [TestMethod]
    public async Task TableFile_MergeKeepsStoredCellsThatTheNewRowLeavesEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), $"table-{Guid.NewGuid():N}.txt.gz");
        try
        {
            var table = new TableFile(path, "Date;A;B", keyColumns: 1, columns: 3);
            table.Set(["2026-12-04", "1", "2"]);
            table.Merge(["2026-12-04", "", "9"]);
            table.Merge(["2026-12-05", "7", ""]);
            await table.SaveAsync();

            var lines = GzipFile.ReadLines(path);
            Assert.AreEqual("2026-12-04;1;9", lines[1]);
            Assert.AreEqual("2026-12-05;7;", lines[2]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public async Task TableFile_WritesOnlyWhenTheContentChanges()
    {
        var path = Path.Combine(Path.GetTempPath(), $"table-{Guid.NewGuid():N}.txt.gz");
        try
        {
            var table = new TableFile(path, "Date;A", keyColumns: 1, columns: 2);
            table.Set(["2026-12-04", "1"]);

            Assert.IsTrue(await table.SaveAsync());
            Assert.IsFalse(await table.SaveAsync());

            var again = new TableFile(path, "Date;A", keyColumns: 1, columns: 2);
            again.Load();
            again.Set(["2026-12-04", "2"]);
            Assert.IsTrue(await again.SaveAsync());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void TableFile_CellsCannotBreakTheSeparator()
    {
        Assert.AreEqual("a,b c", TableFile.Cell("a;b\nc"));
        Assert.AreEqual("", TableFile.Cell((string?)null));
    }
}
