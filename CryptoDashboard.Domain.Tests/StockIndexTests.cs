using CryptoDashboard.Domain.Prices;
using CryptoDashboard.Domain.StockIndices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class StockIndexLevelTests
{
    private static readonly StockIndexDefinition Index = new("GSPC", "^GSPC", "S&P 500", "USA", "USD");

    [TestMethod]
    public void ChangePercent_IsTheChangeAgainstThePreviousClose()
    {
        var level = new StockIndexLevel(Index, new DateOnly(2026, 12, 3), 105m, 100m);

        Assert.AreEqual(5m, level.ChangePercent);
    }

    [TestMethod]
    public void ChangePercent_IsNegativeForAFall()
    {
        var level = new StockIndexLevel(Index, new DateOnly(2026, 12, 3), 95m, 100m);

        Assert.AreEqual(-5m, level.ChangePercent);
    }

    [TestMethod]
    public void ChangePercent_IsNullWithoutAPreviousClose()
    {
        var level = new StockIndexLevel(Index, new DateOnly(2026, 12, 3), 95m, null);

        Assert.IsNull(level.ChangePercent);
    }

    [TestMethod]
    public void ChangePercent_IsNullWhenThePreviousCloseIsNotPositive()
    {
        Assert.IsNull(new StockIndexLevel(Index, new DateOnly(2026, 12, 3), 95m, 0m).ChangePercent);
    }
}

[TestClass]
public class StockIndexCatalogTests
{
    [TestMethod]
    public void Catalog_HasUniqueCodesAndYahooSymbols()
    {
        var all = StockIndexCatalog.All;

        Assert.AreEqual(all.Count, all.Select(index => index.Code).Distinct(StringComparer.Ordinal).Count());
        Assert.AreEqual(all.Count, all.Select(index => index.YahooSymbol).Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void Catalog_CodesAreFileNames()
    {
        // Each code is the name of its candle file, so it must be a plain upper-case name.
        foreach (var index in StockIndexCatalog.All)
        {
            Assert.IsTrue(index.Code.Length > 0 && index.Code.All(c => char.IsAsciiLetterOrDigit(c)), index.Code);
        }
    }

    [TestMethod]
    public void Catalog_CountryAndCurrencyCodesAreWellFormed()
    {
        foreach (var index in StockIndexCatalog.All)
        {
            if (index.CountryCode is { } country)
            {
                Assert.IsTrue(country.Length == 3 && country.All(char.IsAsciiLetterUpper), index.Code);
            }

            Assert.IsTrue(index.Currency.Length == 3 && index.Currency.All(char.IsAsciiLetterUpper), index.Code);
            Assert.IsFalse(string.IsNullOrWhiteSpace(index.Name), index.Code);
        }
    }

    [TestMethod]
    public void Catalog_IncludesTheMajorIndicesOfEachContinent()
    {
        var codes = StockIndexCatalog.All.Select(index => index.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var code in new[] { "GSPC", "FTSE", "GDAXI", "N225", "SENSEX", "AXJO", "BVSP", "GSPTSE" })
        {
            Assert.IsTrue(codes.Contains(code), code);
        }
    }

    [TestMethod]
    public void DataSources_ListTheStockIndexSourceAsItsOwnKind()
    {
        var sources = DataSources.Of(DataSourceKind.StockIndices);

        CollectionAssert.AreEqual(new[] { StockIndexSources.YahooFinance.Name }, sources.Select(source => source.Name).ToArray());
    }
}
