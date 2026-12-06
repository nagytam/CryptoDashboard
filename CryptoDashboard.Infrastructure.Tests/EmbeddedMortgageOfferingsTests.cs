using CryptoDashboard.Domain.Mortgages;
using CryptoDashboard.Infrastructure.Mortgages;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedMortgageOfferingsTests
{
    [TestMethod]
    public void For_EmbeddedSource_HasOneOfferPerProviderOnTheRatesDay()
    {
        var offerings = new EmbeddedMortgageOfferings().For(MortgageSources.VermogensZentrum.Name);

        Assert.IsNotNull(offerings);
        // The file is rewritten with the date of each hourly run, so only a floor is stable.
        Assert.IsTrue(offerings.AsOf >= new DateOnly(2026, 12, 4), $"The rates are dated {offerings.AsOf}.");
        Assert.IsTrue(offerings.Offers.Count >= 10, "The comparison lists about thirty providers.");
        Assert.AreEqual(offerings.Offers.Count, offerings.Offers.Select(offer => offer.Provider).Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(
            offerings.Offers.All(offer => offer.FixedRatesPercent.Keys.All(years => years is >= 1 and <= 15)),
            "Fixed terms are 1 to 15 years.");
        Assert.IsTrue(
            offerings.Offers.All(offer => offer.FixedRatesPercent.Values.All(IsPlausibleRate)
                && (offer.VariableRatePercent is null || IsPlausibleRate(offer.VariableRatePercent.Value))),
            "Rates are percent per year.");
    }

    [TestMethod]
    public void For_UnknownSource_IsNull()
    {
        Assert.IsNull(new EmbeddedMortgageOfferings().For("Nope"));
    }

    [TestMethod]
    public void Parse_ReadsTheRatesOfEachTermAndTheVariableRate_SkippingBadRowsAndProvidersWithoutRates()
    {
        var text = string.Join('\n',
            "Provider;Fixed1Y;Fixed2Y;Fixed3Y;Fixed4Y;Fixed5Y;Fixed6Y;Fixed7Y;Fixed8Y;Fixed9Y;Fixed10Y;Fixed11Y;Fixed12Y;Fixed13Y;Fixed14Y;Fixed15Y;Variable;AsOf",
            Row("Tellco", ["1.20", "", "", "", "", "", "", "", "", "2.10", "", "", "", "", ""], "2.75", "2026-12-04"),
            "",
            Row("Broken", ["n.a."], "", "2026-12-04"),
            Row("Empty", [""], "", "2026-12-04"),
            Row("Variable only", [], "2.90", "2026-12-04"),
            Row("Bad date", [""], "2.90", "not-a-day"),
            "");

        var offerings = EmbeddedMortgageOfferings.Parse(new StringReader(text));

        Assert.IsNotNull(offerings);
        Assert.AreEqual(new DateOnly(2026, 12, 4), offerings.AsOf);
        CollectionAssert.AreEqual(new[] { "Tellco", "Variable only" }, offerings.Offers.Select(offer => offer.Provider).ToArray());

        var tellco = offerings.Offers[0];
        Assert.AreEqual(1.20m, tellco.FixedRatesPercent[1]);
        Assert.AreEqual(2.10m, tellco.FixedRatesPercent[10]);
        Assert.AreEqual(2, tellco.FixedRatesPercent.Count);
        Assert.AreEqual(2.75m, tellco.VariableRatePercent);

        var variableOnly = offerings.Offers[1];
        Assert.AreEqual(0, variableOnly.FixedRatesPercent.Count);
        Assert.AreEqual(2.90m, variableOnly.VariableRatePercent);
    }

    [TestMethod]
    public void Parse_WithoutRows_IsNull()
    {
        Assert.IsNull(EmbeddedMortgageOfferings.Parse(new StringReader("Provider;Fixed1Y\n")));
    }

    private static bool IsPlausibleRate(decimal rate) => rate > 0m && rate < 10m;

    /// <summary>One file row: the provider, the fixed rates from the 1-year term on (the rest of the terms are empty), the variable rate and the day.</summary>
    private static string Row(string provider, string[] fixedFromOneYear, string variable, string day)
    {
        var cells = new List<string> { provider };
        cells.AddRange(fixedFromOneYear);
        cells.AddRange(Enumerable.Repeat(string.Empty, 15 - fixedFromOneYear.Length));
        cells.Add(variable);
        cells.Add(day);
        return string.Join(';', cells);
    }
}
