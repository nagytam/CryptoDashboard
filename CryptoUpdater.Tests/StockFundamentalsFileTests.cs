using CryptoDashboard.Domain.Stocks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class StockFundamentalsFileTests
{
    private static StockFundamentals Company(int rank, string symbol, decimal? marketCap) => new(
        rank, symbol, $"{symbol} Inc; Holdings", "NYSE", "Industrials", "", 10L, marketCap, null, "hold",
        new DateOnly(2026, 12, 3),
        new StockValuation(25m, null, null, null, null, 0.41m, null, null, null, null),
        new StockFinancials(null, 10m, null, null, null, null, null, null, null));

    [TestMethod]
    public void Lines_WriteTheHeaderThenOneLinePerCompany_WithUnknownFiguresEmpty()
    {
        var lines = StockFundamentalsFile.Lines([Company(1, "AAA", 1_000m)]);

        Assert.AreEqual(StockFundamentalsFile.Header, lines[0]);
        var columns = lines[0].Split(';');
        var values = lines[1].Split(';');
        Assert.AreEqual(columns.Length, values.Length);
        Assert.AreEqual("1", values[Array.IndexOf(columns, "Rank")]);
        Assert.AreEqual("AAA", values[Array.IndexOf(columns, "Symbol")]);
        Assert.AreEqual("1000", values[Array.IndexOf(columns, "MarketCap")]);
        Assert.AreEqual("2026-12-03", values[Array.IndexOf(columns, "AsOf")]);
        Assert.AreEqual("0.41", values[Array.IndexOf(columns, "DividendYieldPercent")]);
        Assert.AreEqual("", values[Array.IndexOf(columns, "ForwardPe")]);
        Assert.AreEqual("", values[Array.IndexOf(columns, "Revenue")]);
    }

    [TestMethod]
    public void Lines_ReplaceSemicolonsInText_SoEachCompanyStaysOnItsLine()
    {
        var line = StockFundamentalsFile.Lines([Company(1, "AAA", 1m)])[1];

        Assert.AreEqual(StockFundamentalsFile.Header.Split(';').Length, line.Split(';').Length);
        Assert.IsTrue(line.Contains("AAA Inc, Holdings"));
    }

    [TestMethod]
    public void ReadSnapshot_ReturnsTheDayAndTheSymbolsInRankOrder()
    {
        var path = Path.Combine(Path.GetTempPath(), $"stocks-{Guid.NewGuid():N}.txt.gz");
        try
        {
            GzipFile.WriteLinesAsync(path, StockFundamentalsFile.Lines([Company(1, "BBB", 2m), Company(2, "AAA", 1m)])).Wait();

            var (asOf, symbols) = StockFundamentalsFile.ReadSnapshot(path);

            Assert.AreEqual(new DateOnly(2026, 12, 3), asOf);
            CollectionAssert.AreEqual(new[] { "BBB", "AAA" }, symbols);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestMethod]
    public void ReadSnapshot_OfAMissingFile_HasNoDayAndNoSymbols()
    {
        var (asOf, symbols) = StockFundamentalsFile.ReadSnapshot(Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.txt.gz"));

        Assert.IsNull(asOf);
        Assert.AreEqual(0, symbols.Count);
    }
}

[TestClass]
public class StockUniverseTests
{
    [TestMethod]
    public void Candidates_AreUniqueAndEnoughForTheTopCount()
    {
        var candidates = StockUniverse.Candidates;

        Assert.AreEqual(candidates.Length, candidates.Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(candidates.Length > StockUniverse.TopCount);
        Assert.AreEqual(20, StockUniverse.TopCount);
    }

    [TestMethod]
    public void Candidates_AreYahooTickers()
    {
        foreach (var symbol in StockUniverse.Candidates)
        {
            Assert.IsTrue(symbol.All(c => char.IsAsciiLetterUpper(c) || c == '-'), symbol);
        }
    }
}
