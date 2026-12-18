using CryptoDashboard.Application.Assistant;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class CurrentDateToolTests
{
    [TestMethod]
    public async Task CurrentDate_GivesTodayInUtcWithTheWeekday()
    {
        var tool = new CurrentDateTool(new FixedTime(new DateTimeOffset(2026, 12, 18, 23, 30, 0, TimeSpan.Zero)));

        var text = await tool.InvokeAsync(ToolArguments.Parse("{}"));

        Assert.AreEqual("Today is 2026-12-18 (Friday), in UTC.", text);
    }

    [TestMethod]
    public async Task CurrentDate_ConvertsToUtcBeforeTakingTheDate()
    {
        var tool = new CurrentDateTool(new FixedTime(new DateTimeOffset(2026, 1, 1, 0, 30, 0, TimeSpan.FromHours(2))));

        var text = await tool.InvokeAsync(ToolArguments.Parse("{}"));

        Assert.AreEqual("Today is 2025-12-31 (Wednesday), in UTC.", text);
    }

    [TestMethod]
    public void CurrentDate_HasTheNameAndNoArguments()
    {
        var tool = new CurrentDateTool(TimeProvider.System);

        Assert.AreEqual("get_current_date", tool.Name);
        Assert.AreEqual(0, tool.Parameters.Count);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
