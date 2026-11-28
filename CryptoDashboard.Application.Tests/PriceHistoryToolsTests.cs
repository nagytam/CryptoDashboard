using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PriceHistoryToolsTests
{
    // Three days of Bitcoin: closes 100, 120 and 121. Ethereum has no candles.
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin",
    [
        new CoinPrice(new DateOnly(2024, 1, 1), 100m, 110m, 95m, 100m, 1000m),
        new CoinPrice(new DateOnly(2024, 1, 2), 100m, 125m, 99m, 120m, 2000m),
        new CoinPrice(new DateOnly(2024, 1, 3), 120m, 121m, 118m, 121m, 3000m),
    ]);

    private static readonly CoinHistory Eth = new("ETHUSDT", "Ethereum", []);

    private static readonly FakePriceHistory Prices = new(Btc, Eth);

    private static IReadOnlyDictionary<string, System.Text.Json.JsonElement> Args(string json) => ToolArguments.Parse(json);

    [TestMethod]
    public async Task ListCoins_ShowsTheLatestCloseOfEachCoin()
    {
        var text = await new ListCoinsTool(Prices).InvokeAsync(Args("{}"));

        Assert.AreEqual(
            string.Join(Environment.NewLine,
                "BTC (Bitcoin): latest close $121.00 on 2024-01-03",
                "ETH (Ethereum): no candles"),
            text);
    }

    [TestMethod]
    public async Task GetLatestPrice_FindsTheCoinBySymbolIgnoringCase()
    {
        var text = await new GetLatestPriceTool(Prices).InvokeAsync(Args("{\"symbol\":\"btc\"}"));

        Assert.AreEqual(
            "Bitcoin (BTC), daily candle of 2024-01-03: open $120.00, high $121.00, low $118.00, close $121.00, volume 3,000. " +
            "Change over 1 day: +0.83%, 7 days: n/a, 30 days: n/a.",
            text);
    }

    [TestMethod]
    public async Task GetLatestPrice_AnswersForAnUnknownCoin_WithTheCoinsThatExist()
    {
        var text = await new GetLatestPriceTool(Prices).InvokeAsync(Args("{\"symbol\":\"XRP\"}"));

        Assert.AreEqual("There is no price history for 'XRP'. Available coins: BTC, ETH.", text);
    }

    [TestMethod]
    public async Task GetLatestPrice_AsksForACoin_WhenNoneIsGiven()
    {
        var text = await new GetLatestPriceTool(Prices).InvokeAsync(Args("{}"));

        Assert.AreEqual("No coin was given. Available coins: BTC, ETH.", text);
    }

    [TestMethod]
    public async Task GetPriceChange_MeasuresTheChangeOverTheDays()
    {
        var text = await new GetPriceChangeTool(Prices).InvokeAsync(Args("{\"symbol\":\"BTC\",\"days\":\"2\"}"));

        Assert.AreEqual(
            "Bitcoin (BTC) changed +21.00% over 2 days: from $100.00 on 2024-01-01 to $121.00 on 2024-01-03.",
            text);
    }

    [TestMethod]
    [DataRow("{\"symbol\":\"BTC\"}")]
    [DataRow("{\"symbol\":\"BTC\",\"days\":0}")]
    public async Task GetPriceChange_NeedsAWholeNumberOfAtLeastOneDay(string json)
    {
        var text = await new GetPriceChangeTool(Prices).InvokeAsync(Args(json));

        Assert.AreEqual("The 'days' argument must be a whole number of at least 1.", text);
    }

    [TestMethod]
    public async Task GetPriceChange_ExplainsWhenTheHistoryIsTooShort()
    {
        var text = await new GetPriceChangeTool(Prices).InvokeAsync(Args("{\"symbol\":\"BTC\",\"days\":5}"));

        Assert.AreEqual("Not enough history for Bitcoin to measure 5 days. It has 3 daily candles.", text);
    }

    [TestMethod]
    public async Task GetPriceRange_SummarisesThePeriod()
    {
        var text = await new GetPriceRangeTool(Prices).InvokeAsync(
            Args("{\"symbol\":\"BTC\",\"start_date\":\"2024-01-01\",\"end_date\":\"2024-01-03\"}"));

        Assert.AreEqual(
            "Bitcoin (BTC), 2024-01-01 to 2024-01-03 (3 daily candles): first close $100.00, last close $121.00, change +21.00%. " +
            "Highest high $125.00 on 2024-01-02. Lowest low $95.00 on 2024-01-01. Average close $113.67.",
            text);
    }

    [TestMethod]
    public async Task GetPriceRange_RejectsDatesThatAreNotIsoDates()
    {
        var text = await new GetPriceRangeTool(Prices).InvokeAsync(
            Args("{\"symbol\":\"BTC\",\"start_date\":\"2024-13-01\",\"end_date\":\"2024-01-03\"}"));

        Assert.AreEqual("Both 'start_date' and 'end_date' must be dates in yyyy-MM-dd format.", text);
    }

    [TestMethod]
    public async Task GetPriceRange_RejectsAnEndBeforeTheStart()
    {
        var text = await new GetPriceRangeTool(Prices).InvokeAsync(
            Args("{\"symbol\":\"BTC\",\"start_date\":\"2024-01-03\",\"end_date\":\"2024-01-01\"}"));

        Assert.AreEqual("'end_date' is before 'start_date'.", text);
    }

    [TestMethod]
    public async Task GetPriceRange_SaysWhatTheHistoryCoversWhenThePeriodHasNoCandles()
    {
        var text = await new GetPriceRangeTool(Prices).InvokeAsync(
            Args("{\"symbol\":\"BTC\",\"start_date\":\"2025-01-01\",\"end_date\":\"2025-02-01\"}"));

        Assert.AreEqual(
            "No Bitcoin candles between 2025-01-01 and 2025-02-01. The history covers 2024-01-01 to 2024-01-03.",
            text);
    }

    [TestMethod]
    public void Tools_HaveTheNamesTheModelIsTold()
    {
        CollectionAssert.AreEqual(
            new[] { "list_coins", "get_latest_price", "get_price_change", "get_price_range" },
            new IAiTool[]
            {
                new ListCoinsTool(Prices),
                new GetLatestPriceTool(Prices),
                new GetPriceChangeTool(Prices),
                new GetPriceRangeTool(Prices),
            }.Select(tool => tool.Name).ToArray());
    }
}
