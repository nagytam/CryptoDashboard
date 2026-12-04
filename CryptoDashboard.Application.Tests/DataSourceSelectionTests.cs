using CryptoDashboard.Application.Prices;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.PensionFunds;
using CryptoDashboard.Domain.Pillar3a;
using CryptoDashboard.Domain.Regulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class DataSourceSelectionTests
{
    [TestMethod]
    public void HistorySources_NamesOnlyTheActiveDailySource()
    {
        var yahoo = new AppSettings(["BTCUSDT"], "Yahoo Finance", "Binance", "FRED", "FRED", "FRED", RegulationSources.Survey.Name, RiskFreeRateSources.UsTreasury.Name, Pillar3aSources.VermogensZentrum.Name, BankCryptoPolicySources.TopBanks.Name, PensionFundRateSources.SwissPensionFunds.Name);
        var none = new AppSettings(["BTCUSDT"], "Nope", "Binance", "FRED", "FRED", "FRED", RegulationSources.Survey.Name, RiskFreeRateSources.UsTreasury.Name, Pillar3aSources.VermogensZentrum.Name, BankCryptoPolicySources.TopBanks.Name, PensionFundRateSources.SwissPensionFunds.Name);

        CollectionAssert.AreEqual(new[] { "Yahoo Finance" }, DataSourceSelection.HistorySources(yahoo).Select(s => s.Name).ToArray());
        CollectionAssert.AreEqual(Array.Empty<string>(), DataSourceSelection.HistorySources(none).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void HistorySources_NamesTheBinanceDailySourceWhenItIsActive()
    {
        var binance = new AppSettings(["BTCUSDT"], "Binance Daily", "Binance", "FRED", "FRED", "FRED", RegulationSources.Survey.Name, RiskFreeRateSources.UsTreasury.Name, Pillar3aSources.VermogensZentrum.Name, BankCryptoPolicySources.TopBanks.Name, PensionFundRateSources.SwissPensionFunds.Name);

        CollectionAssert.AreEqual(new[] { "Binance Daily" }, DataSourceSelection.HistorySources(binance).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void HistorySources_NamesTheCoinbaseDailySourceWhenItIsActive()
    {
        var coinbase = new AppSettings(["BTCUSDT"], "Coinbase Daily", "Binance", "FRED", "FRED", "FRED", RegulationSources.Survey.Name, RiskFreeRateSources.UsTreasury.Name, Pillar3aSources.VermogensZentrum.Name, BankCryptoPolicySources.TopBanks.Name, PensionFundRateSources.SwissPensionFunds.Name);

        CollectionAssert.AreEqual(new[] { "Coinbase Daily" }, DataSourceSelection.HistorySources(coinbase).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void LiveSources_NamesOnlyTheActiveRealtimeSource()
    {
        var settings = new AppSettings(["BTCUSDT"], "Yahoo Finance", "Kraken", "FRED", "FRED", "FRED", RegulationSources.Survey.Name, RiskFreeRateSources.UsTreasury.Name, Pillar3aSources.VermogensZentrum.Name, BankCryptoPolicySources.TopBanks.Name, PensionFundRateSources.SwissPensionFunds.Name);

        CollectionAssert.AreEqual(new[] { "Kraken" }, DataSourceSelection.LiveSources(settings).Select(s => s.Name).ToArray());
    }
}
