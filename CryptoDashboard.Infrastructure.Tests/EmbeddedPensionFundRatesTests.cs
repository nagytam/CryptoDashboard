using CryptoDashboard.Domain.PensionFunds;
using CryptoDashboard.Infrastructure.PensionFunds;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedPensionFundRatesTests
{
    [TestMethod]
    public void For_EmbeddedSource_HasOneBvgMinimumPerYearFrom1985To2027()
    {
        var list = new EmbeddedPensionFundRates().For(PensionFundRateSources.SwissPensionFunds.Name);

        Assert.IsNotNull(list);
        Assert.AreEqual(new DateOnly(2026, 12, 4), list.AsOf);
        Assert.AreEqual(43, list.BvgMinimum.Count);
        CollectionAssert.AreEqual(
            Enumerable.Range(1985, 43).ToArray(),
            list.BvgMinimum.Select(rate => rate.Year).ToArray());
    }

    [TestMethod]
    public void BvgMinimum_MatchesTheFederalOfficeTable()
    {
        var rates = new EmbeddedPensionFundRates().For(PensionFundRateSources.SwissPensionFunds.Name)!.BvgMinimum
            .ToDictionary(rate => rate.Year, rate => rate.RatePercent);

        Assert.AreEqual(4.00m, rates[1985]);
        Assert.AreEqual(4.00m, rates[2002]);
        Assert.AreEqual(3.25m, rates[2003]);
        Assert.AreEqual(2.25m, rates[2004]);
        Assert.AreEqual(2.50m, rates[2005]);
        Assert.AreEqual(2.75m, rates[2008]);
        Assert.AreEqual(2.00m, rates[2010]);
        Assert.AreEqual(1.50m, rates[2012]);
        Assert.AreEqual(1.75m, rates[2015]);
        Assert.AreEqual(1.25m, rates[2016]);
        Assert.AreEqual(1.00m, rates[2020]);
        Assert.AreEqual(1.25m, rates[2026]);
        Assert.AreEqual(2.00m, rates[2027]);
    }

    [TestMethod]
    public void Averages_ListTheStudiesNewestFirst()
    {
        var list = new EmbeddedPensionFundRates().For(PensionFundRateSources.SwissPensionFunds.Name)!;

        Assert.AreEqual(5, list.Averages.Count);
        CollectionAssert.AreEqual(
            new[] { 2025, 2025, 2024, 2023, 2022 },
            list.Averages.Select(average => average.Year).ToArray());
        Assert.AreEqual("Swisscanto Pensionskassenstudie", list.Averages[0].Study);
        Assert.AreEqual(4.6m, list.Averages[0].RatePercent);
        Assert.AreEqual(528, list.Averages[0].FundCount);
        Assert.IsNull(list.Averages[1].FundCount);
    }

    [TestMethod]
    public void Averages_Swisscanto2022To2024MatchTheStudies()
    {
        var averages = new EmbeddedPensionFundRates().For(PensionFundRateSources.SwissPensionFunds.Name)!.Averages
            .Where(average => average.Study == "Swisscanto Pensionskassenstudie" && average.Year < 2025)
            .ToDictionary(average => average.Year, average => average.RatePercent);

        Assert.AreEqual(4.3m, averages[2024]);
        Assert.AreEqual(2.44m, averages[2023]);
        Assert.AreEqual(1.9m, averages[2022]);
    }

    [TestMethod]
    public void For_UnknownSource_IsNull()
    {
        Assert.IsNull(new EmbeddedPensionFundRates().For("Nope"));
    }
}
