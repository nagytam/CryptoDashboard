using CryptoDashboard.Domain.RiskFree;
using CryptoDashboard.Infrastructure.RiskFree;
using CryptoDashboard.Maps;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class RiskFreeRatesTests
{
    private static IReadOnlyList<CountryRiskFreeRate> Rates => new EmbeddedCountryRiskFreeRates().Latest;

    [TestMethod]
    public void Rates_HaveOneEntryPerCountryCode()
    {
        var codes = Rates.Select(r => r.Code).ToArray();

        Assert.AreEqual(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(codes.All(code => code.Length == 3 && code.All(char.IsAsciiLetterUpper)));
    }

    [TestMethod]
    public void Rates_ArePlausibleYields()
    {
        foreach (var rate in Rates)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(rate.Name), rate.Code);
            Assert.IsTrue(rate.YieldPercent >= 0m && rate.YieldPercent <= 30m, rate.Code);
            Assert.AreNotEqual(default, rate.Date, rate.Code);
        }
    }

    [TestMethod]
    public void Rates_EveryCountryHasAMapOutline()
    {
        var outlines = WorldCountries.All.Select(s => s.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var rate in Rates)
        {
            Assert.IsTrue(outlines.Contains(rate.Code), rate.Code);
        }
    }

    [TestMethod]
    public void Rates_HaveAnEntryForEveryCountryInTheList()
    {
        // A country without a file in Data/riskfree is left out silently, so the page would show fewer countries.
        CollectionAssert.AreEquivalent(
            RiskFreeCountries.All.Select(c => c.Code).ToArray(),
            Rates.Select(r => r.Code).ToArray());
    }

    [TestMethod]
    public void Rates_IncludeTheUnitedStates()
    {
        Assert.IsTrue(Rates.Any(r => r.Code == "USA"));
    }
}
