using System.Text.Json;
using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class YahooQuoteClientTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 3);

    private const string FullQuote = """
        {
          "price": {
            "longName": "Example Corp; Inc.",
            "currency": "USD",
            "fullExchangeName": "NasdaqGS",
            "marketCap": { "raw": 1000000000, "fmt": "1B" }
          },
          "summaryDetail": {
            "trailingPE": { "raw": 25.5, "fmt": "25.50" },
            "dividendYield": { "raw": 0.0041 },
            "beta": { "raw": 1.2 },
            "fiftyTwoWeekHigh": { "raw": 300.5 },
            "fiftyTwoWeekLow": { "raw": 150.25 }
          },
          "defaultKeyStatistics": {
            "trailingEps": { "raw": 8.88 },
            "sharesOutstanding": { "raw": 14532182000 }
          },
          "financialData": {
            "revenueGrowth": { "raw": 0.1 },
            "grossMargins": { "raw": 0.66000004 },
            "totalDebt": { "raw": 94478999552 },
            "targetMeanPrice": { "raw": 347.5 },
            "recommendationKey": "strong_buy"
          },
          "assetProfile": {
            "sector": "Technology",
            "industry": "Consumer Electronics",
            "fullTimeEmployees": 1200
          }
        }
        """;

    // One franc is 1.25 dollars and one euro is 1.10 dollars on the day of the figures.
    private static readonly FxRates Rates = new(
        [(AsOf, 0.8m)],
        [(AsOf, 1.1m)]);

    private static StockFundamentals Parse(string json, string symbol = "EXMP") =>
        YahooQuoteClient.Parse(symbol, JsonDocument.Parse(json).RootElement, AsOf, Rates);

    [TestMethod]
    public void Parse_ReadsTheProfileAndTheFigures()
    {
        var company = Parse(FullQuote);

        Assert.AreEqual("EXMP", company.Symbol);
        Assert.AreEqual("Example Corp, Inc.", company.Name, "a semicolon in the name would break the file");
        Assert.AreEqual("NasdaqGS", company.Exchange);
        Assert.AreEqual("Technology", company.Sector);
        Assert.AreEqual(1200L, company.Employees);
        Assert.AreEqual(1_000_000_000m, company.MarketCap);
        Assert.AreEqual(AsOf, company.AsOf);
        Assert.AreEqual("strong_buy", company.Recommendation);
        Assert.AreEqual(0, company.Rank, "the rank is given by the ranking, not by the quote");
    }

    [TestMethod]
    public void Parse_ConvertsFractionsToPercentages_AndRoundsFloatNoise()
    {
        var company = Parse(FullQuote);

        Assert.AreEqual(0.41m, company.Valuation.DividendYieldPercent);
        Assert.AreEqual(10m, company.Financials.RevenueGrowthPercent);
        Assert.AreEqual(66m, company.Financials.GrossMarginPercent);
    }

    [TestMethod]
    public void Parse_ReadsTheValuationAndFinancialFigures()
    {
        var company = Parse(FullQuote);

        Assert.AreEqual(25.5m, company.Valuation.TrailingPe);
        Assert.IsNull(company.Valuation.ForwardPe, "a figure the quote lacks stays unknown");
        Assert.AreEqual(8.88m, company.Valuation.TrailingEps);
        Assert.AreEqual(1.2m, company.Valuation.Beta);
        Assert.AreEqual(300.5m, company.Valuation.FiftyTwoWeekHigh);
        Assert.AreEqual(150.25m, company.Valuation.FiftyTwoWeekLow);
        Assert.AreEqual(347.5m, company.Valuation.AnalystTargetPrice);
        Assert.AreEqual(94478999552m, company.Financials.TotalDebt);
        Assert.IsNull(company.Financials.Revenue);
    }

    [TestMethod]
    public void Parse_AMissingModule_LeavesItsFiguresUnknown()
    {
        var company = Parse("""{ "price": { "longName": "Bare Co", "currency": "USD", "marketCap": { "raw": 5 } } }""");

        Assert.AreEqual("Bare Co", company.Name);
        Assert.AreEqual(5m, company.MarketCap);
        Assert.IsNull(company.Valuation.TrailingPe);
        Assert.AreEqual("", company.Sector);
    }

    [TestMethod]
    public void Parse_AQuoteNotInTheCurrencyOfItsSymbol_IsRefused()
    {
        var json = """{ "price": { "currency": "EUR", "marketCap": { "raw": 5 } } }""";

        Assert.ThrowsExactly<InvalidOperationException>(() => Parse(json, "SAP.DE"));
    }

    [TestMethod]
    public void Parse_ASwissQuote_IsConvertedToUsDollars()
    {
        // The price and the market capitalization are in francs; 0.8 francs make one dollar, so a franc is 1.25 dollars.
        var json = """
            {
              "price": { "longName": "Nestle", "currency": "CHF", "marketCap": { "raw": 200000 } },
              "summaryDetail": { "fiftyTwoWeekHigh": { "raw": 80 } },
              "defaultKeyStatistics": { "trailingEps": { "raw": 4 } },
              "financialData": { "financialCurrency": "EUR", "totalRevenue": { "raw": 1000 }, "targetMeanPrice": { "raw": 90 } }
            }
            """;

        var company = Parse(json, "NESN.SW");

        Assert.AreEqual(250000m, company.MarketCap);
        Assert.AreEqual(100m, company.Valuation.FiftyTwoWeekHigh);
        Assert.AreEqual(112.5m, company.Valuation.AnalystTargetPrice);
        Assert.AreEqual(4.4m, company.Valuation.TrailingEps, "earnings per share are in the currency of the financials");
        Assert.AreEqual(1100m, company.Financials.Revenue);
    }

    [TestMethod]
    public void Parse_AFinancialCurrencyWithoutARate_LeavesTheFiguresUnknown_AndKeepsTheCompany()
    {
        // An ADR that reports in yen: the market capitalization is still known, the yen figures are not stored as dollars.
        var json = """
            {
              "price": { "currency": "USD", "marketCap": { "raw": 5000 } },
              "financialData": { "financialCurrency": "JPY", "totalRevenue": { "raw": 1000000 } }
            }
            """;

        var company = Parse(json, "TM");

        Assert.AreEqual(5000m, company.MarketCap);
        Assert.IsNull(company.Financials.Revenue);
    }

    [TestMethod]
    public void Parse_ASwissSymbolQuotedInDollars_IsRefused()
    {
        var json = """{ "price": { "currency": "USD", "marketCap": { "raw": 5 } } }""";

        Assert.ThrowsExactly<InvalidOperationException>(() => Parse(json, "ROG.SW"));
    }
}
