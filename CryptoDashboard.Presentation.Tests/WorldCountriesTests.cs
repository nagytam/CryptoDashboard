using CryptoDashboard.Maps;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class WorldCountriesTests
{
    [TestMethod]
    public void Shapes_HaveOneOutlinePerCountryCode()
    {
        var codes = WorldCountries.All.Select(s => s.Code).ToArray();

        Assert.AreEqual(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void Shapes_AreDrawableSvgPaths()
    {
        foreach (var shape in WorldCountries.All)
        {
            Assert.IsTrue(shape.Path.StartsWith('M'), shape.Code);
            Assert.IsFalse(shape.Path.Contains('"'), shape.Code);
        }
    }

    [TestMethod]
    public void Shapes_IncludeTheMajorCountries()
    {
        var codes = WorldCountries.All.Select(s => s.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var code in new[] { "USA", "CHN", "BRA", "DEU", "IND", "AUS" })
        {
            Assert.IsTrue(codes.Contains(code), code);
        }
    }
}
