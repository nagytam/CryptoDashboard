using System.Globalization;
using CryptoDashboard.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class DisplayFormatTests
{
    private CultureInfo _previous = null!;

    [TestInitialize]
    public void Save() => _previous = CultureInfo.CurrentUICulture;

    [TestCleanup]
    public void Restore() => CultureInfo.CurrentUICulture = _previous;

    [TestMethod]
    public void Numbers_FollowTheChosenLanguage()
    {
        Languages.Apply("en");
        Assert.AreEqual("1,234.50", DisplayFormat.Price(1234.5m));
        Assert.AreEqual("+1.50%", DisplayFormat.Percent(1.5m));

        Languages.Apply("de");
        Assert.AreEqual("1.234,50", DisplayFormat.Price(1234.5m));
        Assert.AreEqual("+1,50%", DisplayFormat.Percent(1.5m));
        Assert.AreEqual("12.346", DisplayFormat.Volume(12345.6m));
    }

    [TestMethod]
    public void SmallPrices_KeepTheirDecimals()
    {
        Languages.Apply("de");
        Assert.AreEqual("0,0123", DisplayFormat.Price(0.0123m));
    }

    [TestMethod]
    public void MissingPercent_IsNotAvailable()
    {
        Languages.Apply("en");
        Assert.AreEqual("n/a", DisplayFormat.Percent(null));
    }
}
