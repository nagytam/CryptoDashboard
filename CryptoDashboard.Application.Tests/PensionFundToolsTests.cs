using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.PensionFunds;
using CryptoDashboard.Domain.PensionFunds;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class PensionFundToolsTests
{
    private static readonly PensionFundRateList List = new(
        PensionFundRateSources.SwissPensionFunds.Name,
        new DateOnly(2026, 12, 4),
        [new BvgMinimumRate(2003, 3.25m), new BvgMinimumRate(2025, 1.25m), new BvgMinimumRate(2026, 1.25m), new BvgMinimumRate(2027, 2.00m)],
        [
            new PensionFundAverageRate(2025, "Swisscanto Pensionskassenstudie", 4.6m, "After inflation", 528),
            new PensionFundAverageRate(2025, "Complementa Pensionskassenstudie", 4.3m, "Not stated", null),
        ]);

    [TestMethod]
    public async Task PensionFundRates_ShowsTheRateInForceNextYearAndTheAverages()
    {
        var text = await new GetPensionFundRatesTool(new FakeRates(List), new FixedTime(new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero)))
            .InvokeAsync(ToolArguments.Parse("{}"));

        Assert.IsTrue(text.Contains("BVG minimum rate in 2026: 1.25%, 2027: 2.00%.", StringComparison.Ordinal), text);
        Assert.IsTrue(text.Contains("2027: 2.00%", StringComparison.Ordinal), text);
        Assert.IsTrue(text.Contains("2025 Swisscanto Pensionskassenstudie: average 4.60% (After inflation, 528 funds).", StringComparison.Ordinal), text);
        Assert.IsTrue(text.Contains("2025 Complementa Pensionskassenstudie: average 4.30% (Not stated).", StringComparison.Ordinal), text);
    }

    [TestMethod]
    public async Task PensionFundRates_NarrowsToOneYear()
    {
        var text = await new GetPensionFundRatesTool(new FakeRates(List), new FixedTime(new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero)))
            .InvokeAsync(ToolArguments.Parse("{\"year\":2003}"));

        Assert.IsTrue(text.Contains("2003: 3.25%", StringComparison.Ordinal), text);
        Assert.IsFalse(text.Contains("2025:", StringComparison.Ordinal), text);
        Assert.IsTrue(text.Contains("No average pension fund rate is compiled for this period.", StringComparison.Ordinal), text);
    }

    [TestMethod]
    public async Task PensionFundRates_SaysSo_WhenAYearIsNotListed()
    {
        var text = await new GetPensionFundRatesTool(new FakeRates(List), new FixedTime(new DateTimeOffset(2026, 12, 4, 0, 0, 0, TimeSpan.Zero)))
            .InvokeAsync(ToolArguments.Parse("{\"year\":1900}"));

        Assert.IsTrue(text.Contains("No pension fund rate is listed for 1900.", StringComparison.Ordinal), text);
    }

    private sealed class FakeRates(PensionFundRateList list) : IPensionFundRates
    {
        public PensionFundRateList? For(string sourceName) => sourceName == list.SourceName ? list : null;
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
