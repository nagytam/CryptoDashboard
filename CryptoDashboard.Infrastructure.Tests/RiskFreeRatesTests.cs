using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Economy;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class RiskFreeRateCsvTests
{
    [TestMethod]
    public void ReadPoints_ReadsDateAndYield_SkippingTheHeaderAndBlankLines()
    {
        var text = "Date;Value\n" +
                   "2026-11-27;4.94\n" +
                   "\n" +
                   "2026-11-30;4.93\n";

        var points = RiskFreeRateCsv.ReadPoints(new StringReader(text));

        Assert.AreEqual(2, points.Count);
        Assert.AreEqual(new DateOnly(2026, 11, 30), points[1].Date);
        Assert.AreEqual(4.93m, points[1].Yield);
    }
}

[TestClass]
public class EmbeddedRiskFreeRatesTests
{
    [TestMethod]
    public void Benchmarks_HoldOneSeriesPerMaturityInOrder()
    {
        var benchmarks = new EmbeddedRiskFreeRates().Benchmarks;

        CollectionAssert.AreEqual(RiskFreeRateTenors.Years.ToArray(), benchmarks.Select(benchmark => benchmark.Years).ToArray());
        CollectionAssert.AreEqual(new[] { "DGS1", "DGS5", "DGS10", "DGS20" }, benchmarks.Select(benchmark => benchmark.Code).ToArray());
    }

    [TestMethod]
    public void Benchmarks_AreInDateOrderAndHaveALatestYield()
    {
        foreach (var benchmark in new EmbeddedRiskFreeRates().Benchmarks)
        {
            Assert.AreEqual("percent per year", benchmark.Unit);
            Assert.IsNotEmpty(benchmark.Points);
            Assert.IsTrue(benchmark.Points.Zip(benchmark.Points.Skip(1)).All(pair => pair.First.Date < pair.Second.Date), benchmark.Code);
            Assert.IsNotNull(benchmark.Latest);
            Assert.IsTrue(benchmark.Points.All(point => point.Yield > 0), benchmark.Code);
        }
    }
}

[TestClass]
public class StaticRateDecisionCalendarTests
{
    [TestMethod]
    public void Decisions_AreInDateOrder()
    {
        var dates = new StaticRateDecisionCalendar().Decisions.Select(decision => decision.Date).ToList();

        CollectionAssert.AreEqual(dates.OrderBy(date => date).ToList(), dates);
    }

    [TestMethod]
    public void Decisions_HaveNoDuplicateDatePerBank()
    {
        var decisions = new StaticRateDecisionCalendar().Decisions;

        Assert.AreEqual(decisions.Count, decisions.Select(decision => (decision.Bank.Name, decision.Date)).Distinct().Count());
    }

    [TestMethod]
    public void Decisions_CoverTheFourCentralBanks()
    {
        var names = new StaticRateDecisionCalendar().Decisions.Select(decision => decision.Bank.Name).Distinct().ToHashSet();

        CollectionAssert.AreEquivalent(CentralBanks.All.Select(bank => bank.Name).ToArray(), names.ToArray());
    }

    [TestMethod]
    public void FederalReserve_HasNoDecisionAtTheOctober2027StrategyMeeting()
    {
        var fed = new StaticRateDecisionCalendar().Decisions.Where(decision => decision.Bank == CentralBanks.FederalReserve).Select(decision => decision.Date);

        CollectionAssert.DoesNotContain(fed.ToList(), new DateOnly(2027, 10, 27));
    }

    [TestMethod]
    public void EuropeanCentralBank_Decides2027OnTheDatesOfItsCalendar()
    {
        var ecb = new StaticRateDecisionCalendar().Decisions
            .Where(decision => decision.Bank == CentralBanks.EuropeanCentralBank && decision.Date.Year == 2027)
            .Select(decision => decision.Date)
            .ToList();

        CollectionAssert.AreEqual(
            new[]
            {
                new DateOnly(2027, 2, 4), new DateOnly(2027, 3, 18), new DateOnly(2027, 4, 29), new DateOnly(2027, 6, 10),
                new DateOnly(2027, 7, 22), new DateOnly(2027, 9, 9), new DateOnly(2027, 10, 28), new DateOnly(2027, 12, 16),
            },
            ecb);
    }
}
