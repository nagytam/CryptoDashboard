using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class StockTests
{
    private static StockFundamentals Company() => new(
        1, "AAPL", "Apple Inc.", "NasdaqGS", "Technology", "Consumer Electronics", null, 5e12m, null, "buy",
        new DateOnly(2026, 12, 3),
        new StockValuation(null, null, null, null, null, null, null, null, null, null),
        new StockFinancials(null, null, null, null, null, null, null, null, null));

    private static CoinPrice Candle(DateOnly date, decimal close) => new(date, close, close, close, close, 1m);

    [TestMethod]
    public void ChangePercent_IsRelativeToTheTradingDaysBack()
    {
        var candles = new[]
        {
            Candle(new DateOnly(2026, 12, 1), 100m),
            Candle(new DateOnly(2026, 12, 2), 110m),
            Candle(new DateOnly(2026, 12, 3), 121m),
        };
        var stock = new Stock(Company(), candles);

        Assert.AreEqual(10m, stock.ChangePercent(1));
        Assert.AreEqual(21m, stock.ChangePercent(2));
    }

    [TestMethod]
    public void ChangePercent_IsNullWhenTheHistoryIsTooShort()
    {
        var stock = new Stock(Company(), [Candle(new DateOnly(2026, 12, 3), 100m)]);

        Assert.IsNull(stock.ChangePercent(1));
    }

    [TestMethod]
    public void Latest_IsTheLastCandle_AndNullWithoutCandles()
    {
        var stock = new Stock(Company(), [Candle(new DateOnly(2026, 12, 2), 1m), Candle(new DateOnly(2026, 12, 3), 2m)]);

        Assert.AreEqual(new DateOnly(2026, 12, 3), stock.Latest!.Date);
        Assert.IsNull(new Stock(Company(), []).Latest);
    }

    [TestMethod]
    public void StockMarketDataSource_IsYahooFinance()
    {
        CollectionAssert.AreEqual(
            new[] { "Yahoo Finance" },
            DataSources.Of(DataSourceKind.StockMarket).Select(source => source.Name).ToArray());
    }
}
