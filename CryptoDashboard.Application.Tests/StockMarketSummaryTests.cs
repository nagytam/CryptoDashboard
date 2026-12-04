using CryptoDashboard.Application.Stocks;
using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class StockMarketSummaryTests
{
    private static Stock Company(string symbol, decimal? marketCap, params DateOnly[] candleDates)
    {
        var fundamentals = new StockFundamentals(
            1, symbol, symbol, "NYSE", "", "", null, marketCap, null, "", new DateOnly(2026, 12, 3),
            new StockValuation(null, null, null, null, null, null, null, null, null, null),
            new StockFinancials(null, null, null, null, null, null, null, null, null));
        var candles = candleDates.Select(date => new CoinPrice(date, 1m, 1m, 1m, 1m, 1m)).ToList();
        return new Stock(fundamentals, candles);
    }

    [TestMethod]
    public void TotalMarketCap_SumsTheCompanies_AndCountsAMissingFigureAsNothing()
    {
        var stocks = new[]
        {
            Company("AAPL", 3_000m),
            Company("MSFT", 2_000m),
            Company("XYZ", null),
        };

        Assert.AreEqual(5_000m, StockMarketSummary.TotalMarketCap(stocks));
    }

    [TestMethod]
    public void NewestCandle_IsTheLatestDateOfAnyCompany()
    {
        var stocks = new[]
        {
            Company("AAPL", 1m, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2)),
            Company("MSFT", 1m, new DateOnly(2026, 12, 3)),
        };

        Assert.AreEqual(new DateOnly(2026, 12, 3), StockMarketSummary.NewestCandle(stocks));
    }

    [TestMethod]
    public void NewestCandle_IsNullWhenNoCompanyHasACandle()
    {
        Assert.IsNull(StockMarketSummary.NewestCandle([Company("AAPL", 1m)]));
        Assert.IsNull(StockMarketSummary.NewestCandle([]));
    }
}
