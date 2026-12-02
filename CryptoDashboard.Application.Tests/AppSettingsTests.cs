using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class AppSettingsTests
{
    private static readonly CoinPrice Candle = new(new DateOnly(2024, 1, 1), 1m, 1m, 1m, 1m, 1m);

    [TestMethod]
    public void Defaults_AreBitcoinEthereumAndSolana()
    {
        CollectionAssert.AreEqual(new[] { "BTCUSDT", "ETHUSDT", "SOLUSDT" }, AppSettings.Defaults.Coins.ToArray());
    }

    [TestMethod]
    public void Normalize_CleansTheSymbols()
    {
        var settings = AppSettings.Normalize([" xrpusdt ", "XRPUSDT", "", "  ", "adausdt"], null, null, null, null, null);

        CollectionAssert.AreEqual(new[] { "XRPUSDT", "ADAUSDT" }, settings.Coins.ToArray());
    }

    [TestMethod]
    public void Normalize_FallsBackToDefaultsWhenNothingIsSelected()
    {
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize([], null, null, null, null, null));
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize(null, null, null, null, null, null));
        Assert.AreEqual(AppSettings.Defaults, AppSettings.Normalize([" "], null, null, null, null, null));
    }

    [TestMethod]
    public void Defaults_UseYahooFinanceForDailyAndBinanceForRealtime()
    {
        Assert.AreEqual("Yahoo Finance", AppSettings.Defaults.DailySource);
        Assert.AreEqual("Binance", AppSettings.Defaults.RealtimeSource);
    }

    [TestMethod]
    public void Normalize_KeepsTheBinanceDailySourceAndTellsItApartFromTheLiveFeed()
    {
        var daily = AppSettings.Normalize(null, "Binance Daily", "Binance", null, null, null);

        Assert.AreEqual("Binance Daily", daily.DailySource);
        Assert.AreEqual("Binance", daily.RealtimeSource);
        // The live feed's name is not a daily source, so it cannot be the daily one.
        Assert.AreEqual(AppSettings.Defaults.DailySource, AppSettings.Normalize(null, "Binance", null, null, null, null).DailySource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownActiveSources()
    {
        var settings = AppSettings.Normalize(null, "Yahoo Finance", "Kraken", null, null, null);

        Assert.AreEqual("Yahoo Finance", settings.DailySource);
        Assert.AreEqual("Kraken", settings.RealtimeSource);
    }

    [TestMethod]
    public void Normalize_FallsBackToTheDefaultOfTheKindWhenASourceIsUnknownOrOfTheWrongKind()
    {
        // A realtime exchange in the daily slot, or an unknown name, is not a valid active source of that kind.
        var settings = AppSettings.Normalize(null, "Binance", "Nope", null, null, null);

        Assert.AreEqual(AppSettings.Defaults.DailySource, settings.DailySource);
        Assert.AreEqual(AppSettings.Defaults.RealtimeSource, settings.RealtimeSource);
    }

    [TestMethod]
    public void DataSources_AreListedByKind()
    {
        CollectionAssert.AreEqual(new[] { "Yahoo Finance", "Binance Daily", "Coinbase Daily" }, DataSources.Of(DataSourceKind.Daily).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "Binance", "Coinbase", "Kraken" }, DataSources.Of(DataSourceKind.Realtime).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void DataSources_ListTheMoneySupplyAndNationalDebtSourcesAsTheirOwnKinds()
    {
        CollectionAssert.AreEqual(new[] { "FRED" }, DataSources.Of(DataSourceKind.MoneySupply).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "FRED" }, DataSources.Of(DataSourceKind.NationalDebt).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(new[] { "Yahoo Finance", "Binance Daily", "Coinbase Daily" }, DataSources.Of(DataSourceKind.Daily).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void Defaults_UseFredForMoneySupplyAndNationalDebt()
    {
        Assert.AreEqual("FRED", AppSettings.Defaults.MoneySupplySource);
        Assert.AreEqual("FRED", AppSettings.Defaults.NationalDebtSource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownMoneySupplyAndNationalDebtSources()
    {
        var settings = AppSettings.Normalize(null, null, null, "FRED", "FRED", null);

        Assert.AreEqual("FRED", settings.MoneySupplySource);
        Assert.AreEqual("FRED", settings.NationalDebtSource);
    }

    [TestMethod]
    public void Normalize_FallsBackForUnknownOrWrongKindEconomicSources()
    {
        // A price source in the money supply slot, or an unknown name in the debt slot, is not a valid source of that kind.
        var settings = AppSettings.Normalize(null, null, null, "Yahoo Finance", "Nope", null);

        Assert.AreEqual(AppSettings.Defaults.MoneySupplySource, settings.MoneySupplySource);
        Assert.AreEqual(AppSettings.Defaults.NationalDebtSource, settings.NationalDebtSource);
    }

    [TestMethod]
    public void DataSources_ListTheInflationSourceAsItsOwnKind()
    {
        CollectionAssert.AreEqual(new[] { "FRED" }, DataSources.Of(DataSourceKind.Inflation).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void Defaults_UseFredForInflation()
    {
        Assert.AreEqual("FRED", AppSettings.Defaults.InflationSource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownInflationSource()
    {
        var settings = AppSettings.Normalize(null, null, null, null, null, "FRED");

        Assert.AreEqual("FRED", settings.InflationSource);
    }

    [TestMethod]
    public void Normalize_FallsBackForUnknownOrWrongKindInflationSource()
    {
        // A national debt source in the inflation slot, or an unknown name, is not a valid inflation source.
        Assert.AreEqual(AppSettings.Defaults.InflationSource, AppSettings.Normalize(null, null, null, null, "FRED", "Nope").InflationSource);
        Assert.AreEqual(AppSettings.Defaults.InflationSource, AppSettings.Normalize(null, null, null, null, null, "Yahoo Finance").InflationSource);
        Assert.AreEqual(AppSettings.Defaults.InflationSource, AppSettings.Normalize(null, null, null, null, null, null).InflationSource);
    }

    [TestMethod]
    public void DataSources_ListTheRegulationSourceAsItsOwnKind()
    {
        CollectionAssert.AreEqual(new[] { "Crypto regulation survey" }, DataSources.Of(DataSourceKind.Regulation).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void Defaults_UseTheCryptoRegulationSurvey()
    {
        Assert.AreEqual("Crypto regulation survey", AppSettings.Defaults.RegulationSource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownRegulationSource()
    {
        var settings = AppSettings.Normalize(null, null, null, null, null, null, "Crypto regulation survey");

        Assert.AreEqual("Crypto regulation survey", settings.RegulationSource);
    }

    [TestMethod]
    public void Normalize_FallsBackForUnknownOrWrongKindRegulationSource()
    {
        // An inflation source in the regulation slot, or an unknown name, is not a valid regulation source.
        Assert.AreEqual(AppSettings.Defaults.RegulationSource, AppSettings.Normalize(null, null, null, null, null, "FRED", "FRED").RegulationSource);
        Assert.AreEqual(AppSettings.Defaults.RegulationSource, AppSettings.Normalize(null, null, null, null, null, null, "Nope").RegulationSource);
        Assert.AreEqual(AppSettings.Defaults.RegulationSource, AppSettings.Normalize(null, null, null, null, null, null).RegulationSource);
    }

    [TestMethod]
    public void Selected_ShowsOnlyTheChosenCoinsThatHaveCandles()
    {
        var coins = new[]
        {
            new CoinHistory("BTCUSDT", "Bitcoin", [Candle]),
            new CoinHistory("XRPUSDT", "XRP", [Candle]),
            new CoinHistory("ADAUSDT", "Cardano", []),
            new CoinHistory("DOGEUSDT", "Dogecoin", [Candle]),
        };

        var shown = DisplayedCoins.Selected(coins, ["DOGEUSDT", "ADAUSDT", "XRPUSDT"]).Select(c => c.Symbol).ToArray();

        CollectionAssert.AreEqual(new[] { "XRPUSDT", "DOGEUSDT" }, shown);
    }

    [TestMethod]
    public void DataSources_ListTheRiskFreeRateSourceAsItsOwnKind()
    {
        CollectionAssert.AreEqual(new[] { "US Treasury" }, DataSources.Of(DataSourceKind.RiskFreeRate).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void Defaults_UseTheUsTreasuryForTheRiskFreeRate()
    {
        Assert.AreEqual("US Treasury", AppSettings.Defaults.RiskFreeRateSource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownRiskFreeRateSourceAndFallsBackForAnyOtherKind()
    {
        Assert.AreEqual("US Treasury", AppSettings.Normalize(null, null, null, null, null, null, null, "US Treasury").RiskFreeRateSource);

        // A money supply source in the risk-free slot, or an unknown name, is not a valid risk-free rate source.
        Assert.AreEqual(AppSettings.Defaults.RiskFreeRateSource, AppSettings.Normalize(null, null, null, null, null, null, null, "FRED").RiskFreeRateSource);
        Assert.AreEqual(AppSettings.Defaults.RiskFreeRateSource, AppSettings.Normalize(null, null, null, null, null, null, null, "Nope").RiskFreeRateSource);
        Assert.AreEqual(AppSettings.Defaults.RiskFreeRateSource, AppSettings.Normalize(null, null, null, null, null, null).RiskFreeRateSource);
    }
}
