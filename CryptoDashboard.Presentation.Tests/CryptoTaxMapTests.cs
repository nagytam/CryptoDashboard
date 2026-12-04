using CryptoDashboard.Domain.Tax;
using CryptoDashboard.Maps;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class CryptoTaxMapTests
{
    // Countries too small to be drawn on the map. They are listed in the table, as on the stock indices page.
    private static readonly HashSet<string> TooSmallToDraw = new(StringComparer.Ordinal) { "SGP" };

    [TestMethod]
    public void EveryTaxCountry_IsDrawnOnTheWorldMap()
    {
        var shapes = WorldCountries.All.Select(shape => shape.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var rule in CryptoTaxCatalog.All.Where(rule => !TooSmallToDraw.Contains(rule.CountryCode)))
        {
            Assert.IsTrue(shapes.Contains(rule.CountryCode), $"{rule.CountryCode} has no outline on the map");
        }
    }
}
