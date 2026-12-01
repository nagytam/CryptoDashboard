using CryptoDashboard.Application.Formatting;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PriceFormattingTests
{
    [TestMethod]
    [DataRow(1234.5, "1,234.50")]
    [DataRow(1d, "1.00")]
    [DataRow(0.5, "0.5000")]
    [DataRow(0.1234567, "0.123457")]
    public void Price_UsesTwoDecimalsAboveOneDollar_AndMoreForSmallerPrices(double value, string expected)
    {
        Assert.AreEqual(expected, PriceFormatting.Price((decimal)value));
    }

    [TestMethod]
    [DataRow(-1234.5, "-1,234.50")]
    [DataRow(-0.5, "-0.5000")]
    public void Price_OfALoss_KeepsTheSameFormatAsAGain(double value, string expected)
    {
        Assert.AreEqual(expected, PriceFormatting.Price((decimal)value));
    }

    [TestMethod]
    [DataRow(2.5, "+2.50%")]
    [DataRow(0d, "+0.00%")]
    [DataRow(-1d, "-1.00%")]
    public void Percent_HasASign(double value, string expected)
    {
        Assert.AreEqual(expected, PriceFormatting.Percent((decimal)value));
    }

    [TestMethod]
    public void Percent_IsNotAvailableWhenThereIsNoValue()
    {
        Assert.AreEqual("n/a", PriceFormatting.Percent(null));
    }

    [TestMethod]
    public void Volume_GroupsThousandsWithoutDecimals()
    {
        Assert.AreEqual("1,234,568", PriceFormatting.Volume(1234567.8m));
    }

    [TestMethod]
    public void Quantity_KeepsUpToEightDecimals()
    {
        Assert.AreEqual("1.5", PriceFormatting.Quantity(1.5m));
        Assert.AreEqual("0.12345679", PriceFormatting.Quantity(0.123456789m));
    }

    [TestMethod]
    public void Date_IsIsoFormatted()
    {
        Assert.AreEqual("2024-01-05", PriceFormatting.Date(new DateOnly(2024, 1, 5)));
    }
}
