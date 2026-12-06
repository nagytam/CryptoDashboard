using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class StockExchangeCatalogTests
{
    [TestMethod]
    public void Catalog_NamesAreUniqueAndCountriesAreTwoLetterCodes()
    {
        var exchanges = StockExchangeCatalog.Exchanges;

        Assert.AreEqual(exchanges.Length, exchanges.Select(exchange => exchange.Name).Distinct().Count());
        Assert.IsTrue(exchanges.All(exchange => exchange.Country.Length == 2 && exchange.Country.All(char.IsUpper)));
    }

    [TestMethod]
    public void Catalog_EveryRegionHasExchanges()
    {
        foreach (var region in Enum.GetValues<StockExchangeRegion>())
        {
            Assert.IsTrue(StockExchangeCatalog.Exchanges.Any(exchange => exchange.Region == region), region.ToString());
        }
    }

    [TestMethod]
    public void Catalog_CapitalizationsArePositive()
    {
        Assert.IsTrue(StockExchangeCatalog.Exchanges.All(exchange => exchange.MarketCapMillions > 0m));
    }

    [TestMethod]
    public void Catalog_TheLargestExchangeIsNasdaq()
    {
        var largest = StockExchangeCatalog.Exchanges.MaxBy(exchange => exchange.MarketCapMillions);

        Assert.AreEqual("Nasdaq US", largest!.Name);
    }

    [TestMethod]
    public void Flag_IsTheRegionalIndicatorPairOfTheCountry()
    {
        var exchange = new StockExchange("Test", "City", "JP", StockExchangeRegion.AsiaPacific, 1m);

        Assert.AreEqual("\U0001F1EF\U0001F1F5", exchange.Flag);
    }
}
