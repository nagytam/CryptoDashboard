using CryptoDashboard.Application.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PortfolioFormatsTests
{
    [TestMethod]
    [DataRow("holdings.csv", PortfolioFormat.Csv)]
    [DataRow("HOLDINGS.OFX", PortfolioFormat.Ofx)]
    [DataRow("holdings.qfx", PortfolioFormat.Qfx)]
    [DataRow("holdings.qif", PortfolioFormat.Qif)]
    [DataRow("holdings.xml", PortfolioFormat.Xml)]
    public void TryFromFileName_RecognisesEachExtension(string fileName, PortfolioFormat expected)
    {
        Assert.IsTrue(PortfolioFormats.TryFromFileName(fileName, out var format));
        Assert.AreEqual(expected, format);
    }

    [TestMethod]
    public void TryFromFileName_RefusesAnotherExtension()
    {
        Assert.IsFalse(PortfolioFormats.TryFromFileName("holdings.txt", out _));
        Assert.IsFalse(PortfolioFormats.TryFromFileName("holdings", out _));
    }

    [TestMethod]
    public void FileName_UsesTheFormatsExtension()
    {
        Assert.AreEqual("cryptodashboard-holdings-2026-12-24.qif", PortfolioFormats.FileName(PortfolioFormat.Qif, new DateOnly(2026, 12, 24)));
    }
}
