using System.Text.Json;
using CryptoUpdater;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class BitcoinTreasuryUpdaterTests
{
    private static readonly DateOnly Day = new(2026, 12, 16);

    private const string Sample = """
        {
          "total_holdings": 1000,
          "companies": [
            {"name": "Strategy", "symbol": "MSTR.US", "country": "US", "total_holdings": 853500.0,
             "total_entry_value_usd": 64346937680.0, "total_current_value_usd": 39432072751.29, "percentage_of_total_supply": 4.064},
            {"name": "Metaplanet", "symbol": "3350.T", "country": "JP", "total_holdings": 44000.0,
             "total_entry_value_usd": 0.0, "total_current_value_usd": 2032819216.2, "percentage_of_total_supply": 0.21},
            {"name": "No holding figure", "symbol": "NONE.US", "country": "US", "total_holdings": null},
            {"name": "No symbol", "symbol": "", "country": "US", "total_holdings": 5}
          ]
        }
        """;

    private static readonly FxRates Rates = new(
        chfPerUsd: [(Day, 0.8m)],
        usdPerEur: [(Day, 1.1m)],
        usdPerUnit: new Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>
        {
            ["JPY"] = [(Day, 0.0065m)],
        });

    private static YahooMarketData Quote(string currency, decimal? price, decimal? marketCap) => new(
        Name: "Name",
        Exchange: "NasdaqGS",
        Currency: currency,
        Price: price,
        ChangePercent: 1.25m,
        MarketCap: marketCap,
        SharesOutstanding: 258_000_000m,
        High52Week: null,
        Low52Week: null);

    // A money cell is written with the decimal's scale (26.0000), so it is compared by value.
    private static decimal Money(string cell) => decimal.Parse(cell, System.Globalization.CultureInfo.InvariantCulture);

    [TestMethod]
    public void Companies_KeepsEveryCompanyWithAHoldingFigureAndSymbol()
    {
        using var document = JsonDocument.Parse(Sample);

        var companies = BitcoinTreasuryUpdater.Companies(document.RootElement);

        Assert.AreEqual(2, companies.Count);
        Assert.AreEqual("MSTR.US", companies[0].Symbol);
        Assert.AreEqual(853_500m, companies[0].Holdings);
        Assert.AreEqual(4.064m, companies[0].SupplyShare);
        // A zero cost is unknown, not a cost of nothing.
        Assert.IsNull(companies[1].EntryValueUsd);
    }

    [TestMethod]
    public void Row_HasSixteenCellsAndNoMarketCellsWithoutAQuote()
    {
        var company = new TreasuryCompany("MSTR.US", "Strategy", "US", 853_500m, 64_346_937_680m, 39_432_072_751m, 4.064m);

        var row = BitcoinTreasuryUpdater.Row(company, Day, quote: null, Rates);

        Assert.AreEqual(BitcoinTreasuryUpdater.Columns, row.Length);
        CollectionAssert.AreEqual(
            new[] { "2026-12-16", "MSTR.US", "Strategy", "US", "853500", "64346937680", "39432072751", "4.064" },
            row[..8]);
        Assert.IsTrue(row[8..].All(cell => cell.Length == 0));
    }

    [TestMethod]
    public void Row_WithoutTheHoldingsTaken_LeavesTheHoldingCellsEmptyForTheStoredOnes()
    {
        var company = new TreasuryCompany("MSTR.US", "Strategy", "US", 853_500m, null, 39_432_072_751m, 4.064m);

        var row = BitcoinTreasuryUpdater.Row(company, Day, quote: null, Rates, takeHoldings: false);

        Assert.AreEqual("MSTR.US", row[1]);
        Assert.IsTrue(row[4..8].All(cell => cell.Length == 0));
    }

    [TestMethod]
    public void Row_ConvertsAForeignQuoteToDollars()
    {
        var company = new TreasuryCompany("3350.T", "Metaplanet", "JP", 44_000m, null, 2_000_000_000m, 0.21m);

        var row = BitcoinTreasuryUpdater.Row(company, Day, Quote("JPY", price: 4000m, marketCap: 1_000_000_000m), Rates);

        Assert.AreEqual("JPY", row[9]);
        Assert.AreEqual(26m, Money(row[10]));
        Assert.AreEqual(6_500_000m, Money(row[11]));
    }

    [TestMethod]
    public void Row_DividesLondonPenceByOneHundred()
    {
        var company = new TreasuryCompany("BTC.L", "London Bitcoin Company", "GB", 85.97m, null, 6_000_000m, null);
        var rates = new FxRates(chfPerUsd: [(Day, 0.8m)], usdPerEur: [(Day, 1.1m)], usdPerUnit: new Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>
        {
            ["GBP"] = [(Day, 1.25m)],
        });

        var row = BitcoinTreasuryUpdater.Row(company, Day, Quote("GBp", price: 800m, marketCap: 100_000_000m), rates);

        Assert.AreEqual("GBP", row[9]);
        Assert.AreEqual(10m, Money(row[10]));
        Assert.AreEqual(1_250_000m, Money(row[11]));
    }

    [TestMethod]
    public void Row_LeavesDollarFiguresEmptyForACurrencyWithoutARate()
    {
        var company = new TreasuryCompany("GPUS.US", "Hyperscale Data", "US", 1_106m, null, null, null);

        var row = BitcoinTreasuryUpdater.Row(company, Day, Quote("SEK", price: 10m, marketCap: 1_000_000m), Rates);

        Assert.AreEqual("SEK", row[9]);
        Assert.AreEqual("", row[10]);
        Assert.AreEqual("", row[11]);
        Assert.AreEqual("1.25", row[15]);
    }

    [TestMethod]
    public void YahooSymbol_DropsTheUsSuffixOnly()
    {
        Assert.AreEqual("MSTR", BitcoinTreasuryUpdater.YahooSymbol("MSTR.US"));
        Assert.AreEqual("3350.T", BitcoinTreasuryUpdater.YahooSymbol("3350.T"));
        Assert.AreEqual("SWC.L", BitcoinTreasuryUpdater.YahooSymbol("SWC.L"));
    }

    [TestMethod]
    public void Fx_InvertsTheYenAndKeepsThePound()
    {
        var yen = new FxRates(chfPerUsd: [(Day, 0.8m)], usdPerEur: [(Day, 1.1m)], usdPerUnit: new Dictionary<string, IEnumerable<(DateOnly Date, decimal Rate)>>
        {
            ["JPY"] = [(Day, 1m / 150m)],
        });

        Assert.IsTrue(yen.Supports("JPY"));
        Assert.AreEqual(1m / 150m, yen.UsdPerUnit("JPY", Day));
        Assert.IsFalse(yen.Supports("SEK"));
    }
}
