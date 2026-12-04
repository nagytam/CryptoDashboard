using CryptoDashboard.Domain.StockIndices;
using CryptoDashboard.Maps;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class StockIndicesTests
{
    // Countries too small for the 110m outlines of the map. Their indices are listed in the table only.
    private static readonly string[] CountriesWithoutOutline = ["HKG", "SGP"];

    [TestMethod]
    public void Catalog_EveryCountryWithAnIndexHasAMapOutlineExceptTheSmallOnes()
    {
        var outlines = WorldCountries.All.Select(shape => shape.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var index in StockIndexCatalog.All.Where(index => index.CountryCode is not null))
        {
            var country = index.CountryCode!;
            Assert.IsTrue(outlines.Contains(country) || CountriesWithoutOutline.Contains(country), $"{index.Code} {country}");
        }
    }

    [TestMethod]
    public void Catalog_TheSmallCountriesWithoutOutlineAreStillInTheCatalog()
    {
        foreach (var code in CountriesWithoutOutline)
        {
            Assert.IsTrue(StockIndexCatalog.All.Any(index => index.CountryCode == code), code);
        }
    }
}
