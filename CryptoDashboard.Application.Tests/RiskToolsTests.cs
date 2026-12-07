using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

/// <summary>Fixed Treasury yields for the tests.</summary>
internal sealed class FixedTreasuryRates(params RiskFreeRateHistory[] benchmarks) : IRiskFreeRateHistory
{
    public IReadOnlyList<RiskFreeRateHistory> Benchmarks => benchmarks;
}

[TestClass]
public class RiskToolsTests
{
    private static readonly DateOnly Start = new(2025, 1, 1);

    private static CoinHistory Coin(string symbol, Func<int, decimal> close, int days = 60)
    {
        var candles = Enumerable.Range(0, days)
            .Select(i => new CoinPrice(Start.AddDays(i), close(i), close(i), close(i), close(i), 1m))
            .ToList();
        return new CoinHistory(symbol, symbol, candles);
    }

    private static RiskFreeRateHistory OneYear(decimal yield) =>
        new(1, "DGS1", "1-year Treasury", "percent", [new RiskFreeRatePoint(Start, yield)]);

    private static async Task<string> Run(IAiTool tool, string json) =>
        await tool.InvokeAsync(ToolArguments.Parse(json));

    [TestMethod]
    public async Task GetRiskStatistics_OneCoin_ReportsTheStatisticsAndTheRiskFreeRate()
    {
        var prices = new FakePriceHistory(Coin("BTCUSDT", i => 100m + i));
        var tool = new GetRiskStatisticsTool(prices, new FixedTreasuryRates(OneYear(2m)));

        var text = await Run(tool, """{"symbol":"btc"}""");

        StringAssert.StartsWith(text, "BTC (60 days,");
        StringAssert.Contains(text, "annualised volatility");
        StringAssert.Contains(text, "Sharpe ratio uses a risk-free rate of 2.00% a year");
    }

    [TestMethod]
    public async Task GetRiskStatistics_NoRiskFreeRate_SaysThatNoSharpeRatioIsGiven()
    {
        var prices = new FakePriceHistory(Coin("ETHUSDT", i => 100m + i));
        var tool = new GetRiskStatisticsTool(prices, new FixedTreasuryRates());

        var text = await Run(tool, "{}");

        StringAssert.Contains(text, "No risk-free rate is available, so no Sharpe ratio is given.");
    }

    [TestMethod]
    public async Task GetRiskStatistics_UnknownCoin_NamesTheAvailableCoins()
    {
        var prices = new FakePriceHistory(Coin("BTCUSDT", i => 100m + i));
        var tool = new GetRiskStatisticsTool(prices, new FixedTreasuryRates());

        var text = await Run(tool, """{"symbol":"XYZ"}""");

        StringAssert.Contains(text, "There is no price history for 'XYZ'");
    }

    [TestMethod]
    public async Task GetRiskStatistics_ShortHistory_SaysHowManyDaysAreNeeded()
    {
        var prices = new FakePriceHistory(Coin("BTCUSDT", i => 100m + i, days: 10));
        var tool = new GetRiskStatisticsTool(prices, new FixedTreasuryRates());

        var text = await Run(tool, """{"symbol":"BTC"}""");

        StringAssert.Contains(text, "10 days of history; at least 30 are needed.");
    }

    [TestMethod]
    public async Task GetReturnCorrelation_TheSameMoves_AreCorrelatedPerfectly()
    {
        Func<int, decimal> closes = i => 100m + (i % 4) * 3m + i / 5m;
        var prices = new FakePriceHistory(Coin("BTCUSDT", closes), Coin("ETHUSDT", closes));
        var tool = new GetReturnCorrelationTool(prices);

        var text = await Run(tool, """{"first":"BTC","second":"ETH"}""");

        StringAssert.Contains(text, "a correlation of 1.00 over 59 shared days");
    }

    [TestMethod]
    public async Task GetReturnCorrelation_MissingCoin_NamesTheCoinThatIsUnknown()
    {
        var prices = new FakePriceHistory(Coin("BTCUSDT", i => 100m + i));
        var tool = new GetReturnCorrelationTool(prices);

        var text = await Run(tool, """{"first":"BTC","second":"NOPE"}""");

        StringAssert.Contains(text, "There is no price history for 'NOPE'");
    }
}
