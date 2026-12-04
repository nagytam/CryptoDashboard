using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class BankCryptoPolicySettingsTests
{
    [TestMethod]
    public void DataSources_ListTheTopBanksAsTheirOwnKind()
    {
        CollectionAssert.AreEqual(
            new[] { BankCryptoPolicySources.TopBanks.Name },
            DataSources.Of(DataSourceKind.BankCryptoPolicy).Select(s => s.Name).ToArray());
    }

    [TestMethod]
    public void Defaults_UseTheTopBanksSource()
    {
        Assert.AreEqual(BankCryptoPolicySources.TopBanks.Name, AppSettings.Defaults.BankCryptoPolicySource);
    }

    [TestMethod]
    public void Normalize_KeepsTheKnownSourceAndFallsBackForWrongOrUnknownKind()
    {
        Assert.AreEqual(BankCryptoPolicySources.TopBanks.Name,
            AppSettings.Normalize(null, null, null, null, null, null, null, null, null, BankCryptoPolicySources.TopBanks.Name).BankCryptoPolicySource);
        Assert.AreEqual(AppSettings.Defaults.BankCryptoPolicySource,
            AppSettings.Normalize(null, null, null, null, null, null, null, null, null, "Nope").BankCryptoPolicySource);
        Assert.AreEqual(AppSettings.Defaults.BankCryptoPolicySource,
            AppSettings.Normalize(null, null, null, null, null, null, null, null, null, "FRED").BankCryptoPolicySource);
        Assert.AreEqual(AppSettings.Defaults.BankCryptoPolicySource,
            AppSettings.Normalize(null, null, null, null, null, null).BankCryptoPolicySource);
    }
}
