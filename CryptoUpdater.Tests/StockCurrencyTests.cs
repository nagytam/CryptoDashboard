using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class FxRatesTests
{
    private static FxRates Rates() => new(
        [(new DateOnly(2026, 12, 3), 0.5m), (new DateOnly(2026, 12, 1), 0.8m)],
        [(new DateOnly(2026, 12, 1), 1.1m)]);

    [TestMethod]
    public void UsdPerUnit_OfDollarsIsOne()
    {
        Assert.AreEqual(1m, Rates().UsdPerUnit("USD", new DateOnly(2026, 12, 2)));
    }

    [TestMethod]
    public void UsdPerUnit_OfFrancsIsTheInverseOfTheDollarRate()
    {
        // FRED gives francs per dollar: 0.8 francs make one dollar, so one franc is 1.25 dollars.
        Assert.AreEqual(1.25m, Rates().UsdPerUnit("CHF", new DateOnly(2026, 12, 1)));
    }

    [TestMethod]
    public void UsdPerUnit_UsesTheLastRateOnOrBeforeTheDay()
    {
        // The rate of 3 December (0.5) is not used for 2 December, which falls back to the rate of 1 December.
        Assert.AreEqual(1.25m, Rates().UsdPerUnit("CHF", new DateOnly(2026, 12, 2)));
        Assert.AreEqual(2m, Rates().UsdPerUnit("CHF", new DateOnly(2026, 12, 3)));
        Assert.AreEqual(2m, Rates().UsdPerUnit("CHF", new DateOnly(2026, 12, 9)));
    }

    [TestMethod]
    public void UsdPerUnit_OfEurosIsDollarsPerEuro()
    {
        Assert.AreEqual(1.1m, Rates().UsdPerUnit("EUR", new DateOnly(2026, 12, 5)));
    }

    [TestMethod]
    public void UsdPerUnit_BeforeTheFirstRate_IsRefused()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Rates().UsdPerUnit("CHF", new DateOnly(2026, 11, 30)));
    }

    [TestMethod]
    public void UsdPerUnit_OfAnUnknownCurrency_IsRefused()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => Rates().UsdPerUnit("GBP", new DateOnly(2026, 12, 1)));
    }

    [TestMethod]
    public void Load_ReadsTheFredFilesOfTheFolder()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            GzipFile.WriteLinesAsync(Path.Combine(folder, "DEXSZUS.txt.gz"), ["Date;Value", "2026-12-01;0.8", "2026-12-02;."]).Wait();
            GzipFile.WriteLinesAsync(Path.Combine(folder, "DEXUSEU.txt.gz"), ["Date;Value", "2026-12-01;1.1"]).Wait();

            var rates = FxRates.Load(folder);

            Assert.AreEqual(1.25m, rates.UsdPerUnit("CHF", new DateOnly(2026, 12, 2)), "the day with no rate (.) falls back to the day before");
            Assert.AreEqual(1.1m, rates.UsdPerUnit("EUR", new DateOnly(2026, 12, 1)));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [TestMethod]
    public void Supports_ForintsOnlyWhenTheForintSeriesIsThere()
    {
        var without = new FxRates([(new DateOnly(2026, 12, 1), 0.8m)], [(new DateOnly(2026, 12, 1), 1.1m)]);
        var with = new FxRates([(new DateOnly(2026, 12, 1), 0.8m)], [(new DateOnly(2026, 12, 1), 1.1m)], [(new DateOnly(2026, 12, 1), 300m)]);

        Assert.IsFalse(without.Supports("HUF"));
        Assert.IsTrue(with.Supports("HUF"));
        Assert.AreEqual(1m / 300m, with.UsdPerUnit("HUF", new DateOnly(2026, 12, 2)));
        Assert.IsFalse(with.Supports("JPY"));
    }

    [TestMethod]
    public void Load_WithoutTheFile_IsRefused()
    {
        var folder = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => FxRates.Load(folder));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}

[TestClass]
public class CurrencyConvertedCandleSourceTests
{
    private sealed class FixedCandles(params (DateOnly Date, string Line)[] candles) : ICandleSource
    {
        public string Name => "Fixed";

        public bool TradesEveryDay => false;

        public DateOnly? EarliestDay(string symbol) => null;

        public Task<List<(DateOnly Date, string Line)>> FetchAsync(string symbol, DateOnly from, DateOnly to) =>
            Task.FromResult(candles.ToList());
    }

    [TestMethod]
    public async Task FetchAsync_ConvertsThePricesAndKeepsTheVolume()
    {
        var rates = new FxRates([(new DateOnly(2026, 12, 3), 0.8m)], [(new DateOnly(2026, 12, 3), 1.1m)]);
        var inner = new FixedCandles((new DateOnly(2026, 12, 3), "2026-12-03;100;110;90;105;1000"));
        var source = new CurrencyConvertedCandleSource(inner, "CHF", rates);

        var candles = await source.FetchAsync("NESN.SW", new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3));

        var (date, line) = Assert.ContainsSingle(candles);
        Assert.AreEqual(new DateOnly(2026, 12, 3), date);
        Assert.AreEqual("2026-12-03;125;137.5;112.5;131.25;1000", line);
    }

    [TestMethod]
    public void TheSourceKeepsTheNameAndTheStockRules()
    {
        var rates = new FxRates([(new DateOnly(2026, 12, 3), 0.8m)], [(new DateOnly(2026, 12, 3), 1.1m)]);
        var source = new CurrencyConvertedCandleSource(new FixedCandles(), "CHF", rates);

        Assert.AreEqual("Fixed", source.Name);
        Assert.IsFalse(source.TradesEveryDay);
        Assert.IsNull(source.EarliestDay("NESN.SW"));
    }
}
