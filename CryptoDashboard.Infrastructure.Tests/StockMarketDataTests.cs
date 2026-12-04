using CryptoDashboard.Domain.Stocks;
using CryptoDashboard.Infrastructure.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class StockFundamentalsCsvTests
{
    [TestMethod]
    public void ReadRows_ReadsTheColumnsByName_AndLeavesAnEmptyOrMissingFigureUnknown()
    {
        // Revenue and Recommendation are missing from the header, TrailingPe is empty on the line.
        var text = "Rank;Symbol;Name;MarketCap;AsOf;TrailingPe\n" +
                   "2;MSFT;Microsoft Corporation;3468849577984;2026-12-03;\n";

        var rows = StockFundamentalsCsv.ReadRows(new StringReader(text));

        Assert.AreEqual(1, rows.Count);
        var company = rows[0];
        Assert.AreEqual(2, company.Rank);
        Assert.AreEqual("MSFT", company.Symbol);
        Assert.AreEqual("Microsoft Corporation", company.Name);
        Assert.AreEqual(3468849577984m, company.MarketCap);
        Assert.AreEqual(new DateOnly(2026, 12, 3), company.AsOf);
        Assert.IsNull(company.Valuation.TrailingPe);
        Assert.IsNull(company.Financials.Revenue);
        Assert.AreEqual("", company.Recommendation);
    }

    [TestMethod]
    public void ReadRows_ReadsDecimalsWithAPointAndSkipsBlankLines()
    {
        var text = "Rank;Symbol;Name;DividendYieldPercent;Employees\n" +
                   "\n" +
                   "1;NVDA;NVIDIA Corporation;0.66;42000\n";

        var company = StockFundamentalsCsv.ReadRows(new StringReader(text)).Single();

        Assert.AreEqual(0.66m, company.Valuation.DividendYieldPercent);
        Assert.AreEqual(42000L, company.Employees);
    }

    [TestMethod]
    public void ReadRows_ALineWithoutARank_IsAFormatError()
    {
        var text = "Symbol;Name\nAAPL;Apple Inc.\n";

        Assert.ThrowsExactly<FormatException>(() => StockFundamentalsCsv.ReadRows(new StringReader(text)));
    }
}

[TestClass]
public class EmbeddedStockMarketTests
{
    private static IReadOnlyList<CryptoDashboard.Domain.Stocks.Stock> Stocks => new EmbeddedStockMarket().Stocks;

    [TestMethod]
    public void Stocks_AreTheTwentyLargestCompaniesRankedByMarketCap()
    {
        var stocks = Stocks;

        Assert.AreEqual(20, stocks.Count);
        CollectionAssert.AreEqual(Enumerable.Range(1, 20).ToArray(), stocks.Select(s => s.Fundamentals.Rank).ToArray());
        var caps = stocks.Select(s => s.Fundamentals.MarketCap!.Value).ToArray();
        CollectionAssert.AreEqual(caps.OrderByDescending(c => c).ToArray(), caps);
    }

    [TestMethod]
    public void Stocks_HaveUniqueSymbolsNamesAndADatedMarketCap()
    {
        var stocks = Stocks;

        Assert.AreEqual(stocks.Count, stocks.Select(s => s.Symbol).Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(stocks.All(s => !string.IsNullOrWhiteSpace(s.Name)));
        Assert.IsTrue(stocks.All(s => s.Fundamentals.MarketCap is > 0m));
        Assert.IsTrue(stocks.All(s => s.Fundamentals.AsOf != default));
    }

    [TestMethod]
    public void Stocks_HaveAscendingDailyCandles_OfThePositivePrices()
    {
        foreach (var stock in Stocks)
        {
            Assert.IsTrue(stock.Candles.Count > 0, stock.Symbol);
            for (var i = 1; i < stock.Candles.Count; i++)
            {
                Assert.IsTrue(stock.Candles[i].Date > stock.Candles[i - 1].Date, stock.Symbol);
            }

            Assert.IsTrue(stock.Candles.All(c => c.Open > 0 && c.High >= c.Low && c.Close > 0), stock.Symbol);
            Assert.IsTrue(stock.Latest!.Date >= stock.Fundamentals.AsOf, stock.Symbol);
        }
    }

    [TestMethod]
    public void Stocks_HavePlausiblePricesAndDividendYields()
    {
        foreach (var stock in Stocks)
        {
            Assert.IsTrue(stock.Latest!.Close < 100_000m, stock.Symbol);
            Assert.IsTrue(stock.Fundamentals.Valuation.DividendYieldPercent is null or >= 0m and < 30m, stock.Symbol);
        }
    }
}
