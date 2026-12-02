using CryptoDashboard.Domain.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class ExchangeRateHistoryTests
{
    private static readonly ExchangeRateHistory Eur = new("EUR", "USD", "Euro to US dollar",
    [
        new ExchangeRatePoint(new DateOnly(2026, 11, 20), 1.10m),
        new ExchangeRatePoint(new DateOnly(2026, 11, 23), 1.20m),
        new ExchangeRatePoint(new DateOnly(2026, 11, 30), 1.30m),
    ]);

    [TestMethod]
    public void RateOn_ReturnsTheRateOfTheDay()
    {
        Assert.AreEqual(1.20m, Eur.RateOn(new DateOnly(2026, 11, 23)));
    }

    [TestMethod]
    public void RateOn_ReturnsTheLastRateBeforeAWeekendOrHoliday()
    {
        Assert.AreEqual(1.20m, Eur.RateOn(new DateOnly(2026, 11, 28)));
        Assert.AreEqual(1.30m, Eur.RateOn(new DateOnly(2026, 12, 15)));
    }

    [TestMethod]
    public void RateOn_IsNullBeforeTheFirstRate()
    {
        Assert.IsNull(Eur.RateOn(new DateOnly(2026, 11, 19)));
        Assert.IsNull(new ExchangeRateHistory("EUR", "USD", "Empty", []).RateOn(new DateOnly(2026, 11, 19)));
    }
}

[TestClass]
public class CurrencyConversionTests
{
    // EUR is worth 1.25 USD and USD buys 150 JPY on every day in this test.
    private static readonly IReadOnlyList<ExchangeRateHistory> Series =
    [
        new ExchangeRateHistory("EUR", "USD", "Euro to US dollar", [new ExchangeRatePoint(new DateOnly(2026, 1, 1), 1.25m)]),
        new ExchangeRateHistory("USD", "JPY", "US dollar to yen", [new ExchangeRatePoint(new DateOnly(2026, 1, 1), 150m)]),
    ];

    private static readonly DateOnly Day = new(2026, 6, 1);

    [TestMethod]
    public void ConvertAmount_FromADollarQuotedCurrencyToDollars_MultipliesByTheRate()
    {
        Assert.AreEqual(125m, CurrencyConversion.ConvertAmount(Series, 100m, "EUR", "USD", Day));
    }

    [TestMethod]
    public void ConvertAmount_FromDollarsToAForeignCurrency_UsesTheInverseOfTheRate()
    {
        Assert.AreEqual(15000m, CurrencyConversion.ConvertAmount(Series, 100m, "USD", "JPY", Day));
    }

    [TestMethod]
    public void ConvertAmount_BetweenTwoForeignCurrencies_GoesThroughDollars()
    {
        // 100 EUR = 125 USD = 18750 JPY.
        Assert.AreEqual(18750m, CurrencyConversion.ConvertAmount(Series, 100m, "EUR", "JPY", Day));
    }

    [TestMethod]
    public void ConvertAmount_ToTheSameCurrency_IsTheAmountItself()
    {
        Assert.AreEqual(42m, CurrencyConversion.ConvertAmount([], 42m, "GBP", "GBP", Day));
    }

    [TestMethod]
    public void PerDollarSeries_OfADollarQuotedCurrency_InvertsTheRates()
    {
        var points = CurrencyConversion.PerDollarSeries(Series, "EUR");

        Assert.IsNotNull(points);
        Assert.AreEqual(1, points.Count);
        Assert.AreEqual(new DateOnly(2026, 1, 1), points[0].Date);
        Assert.AreEqual(1m / 1.25m, points[0].Rate, 0.0000000001m);
    }

    [TestMethod]
    public void PerDollarSeries_OfADollarBaseSeries_KeepsTheRates()
    {
        var points = CurrencyConversion.PerDollarSeries(Series, "JPY");

        Assert.IsNotNull(points);
        Assert.AreEqual(150m, points[0].Rate);
    }

    [TestMethod]
    public void PerDollarSeries_IsNullForDollarsOrAnUnlinkedCurrency()
    {
        Assert.IsNull(CurrencyConversion.PerDollarSeries(Series, "USD"));
        Assert.IsNull(CurrencyConversion.PerDollarSeries(Series, "GBP"));
    }

    [TestMethod]
    public void PerDollarSeries_SkipsZeroRates()
    {
        var series = new List<ExchangeRateHistory>
        {
            new("USD", "CHF", "US dollar to Swiss franc",
            [
                new ExchangeRatePoint(new DateOnly(2026, 1, 1), 0m),
                new ExchangeRatePoint(new DateOnly(2026, 1, 2), 0.9m),
            ]),
        };

        var points = CurrencyConversion.PerDollarSeries(series, "CHF");

        Assert.IsNotNull(points);
        Assert.AreEqual(1, points.Count);
        Assert.AreEqual(new DateOnly(2026, 1, 2), points[0].Date);
    }

    [TestMethod]
    public void ConvertAmount_IsNullWhenARateIsMissing()
    {
        Assert.IsNull(CurrencyConversion.ConvertAmount(Series, 100m, "GBP", "USD", Day));
        Assert.IsNull(CurrencyConversion.ConvertAmount(Series, 100m, "EUR", "USD", new DateOnly(2025, 1, 1)));
    }
}

[TestClass]
public class CurrencyListTests
{
    private static readonly IReadOnlyList<ExchangeRateHistory> Series =
    [
        new ExchangeRateHistory("EUR", "USD", "Euro", [new ExchangeRatePoint(new DateOnly(2026, 11, 20), 1.1m)]),
        new ExchangeRateHistory("USD", "JPY", "Yen", [new ExchangeRatePoint(new DateOnly(2026, 11, 24), 150m)]),
    ];

    [TestMethod]
    public void Currencies_ListsEveryCodeWithUsdOnceInAlphabeticalOrder()
    {
        CollectionAssert.AreEqual(new[] { "EUR", "JPY", "USD" }, CurrencyConversion.Currencies(Series).ToList());
    }

    [TestMethod]
    public void LatestDate_IsTheNewestRateDayOfAnySeries()
    {
        Assert.AreEqual(new DateOnly(2026, 11, 24), CurrencyConversion.LatestDate(Series));
        Assert.IsNull(CurrencyConversion.LatestDate([]));
    }

    [TestMethod]
    public void ConvertAmount_ZeroRate_IsNotAConversion()
    {
        var zero = new ExchangeRateHistory("EUR", "USD", "Euro to US dollar",
        [
            new ExchangeRatePoint(new DateOnly(2026, 11, 20), 0m),
        ]);
        var inverse = new ExchangeRateHistory("USD", "JPY", "US dollar to yen",
        [
            new ExchangeRatePoint(new DateOnly(2026, 11, 20), 0m),
        ]);

        Assert.IsNull(CurrencyConversion.ConvertAmount([zero], 100m, "EUR", "USD", new DateOnly(2026, 11, 20)));
        Assert.IsNull(CurrencyConversion.ConvertAmount([inverse], 100m, "USD", "JPY", new DateOnly(2026, 11, 20)));
    }
}
