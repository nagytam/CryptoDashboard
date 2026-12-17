using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Treasuries;
using CryptoDashboard.Domain.Treasuries;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class TreasuryToolsTests
{
    private static readonly DateOnly Day = new(2026, 12, 16);

    private static BitcoinTreasuryCompanyDay Company(string name, string symbol, decimal holdings) => new(
        Day, symbol, name, "US", holdings, 1_000m, holdings * 100m, 1m, "NASDAQ", "USD", 100m, holdings * 200m, null, null, null, 1.5m);

    [TestMethod]
    public async Task Tool_SaysSo_WhenThereIsNoData()
    {
        var text = await new GetBitcoinTreasuryCompaniesTool(new FakeTreasuries()).InvokeAsync(ToolArguments.Parse("{}"));

        Assert.AreEqual("No bitcoin treasury company data is available.", text);
    }

    [TestMethod]
    public async Task Tool_ListsTheLargestHoldingFirstWithItsMnav()
    {
        var tool = new GetBitcoinTreasuryCompaniesTool(new FakeTreasuries(Company("Metaplanet", "3350.T", 44_000m), Company("Strategy", "MSTR.US", 853_500m)));

        var text = await tool.InvokeAsync(ToolArguments.Parse("{}"));

        StringAssert.StartsWith(text, "Strategy (MSTR.US, US): 853,500 BTC");
        StringAssert.Contains(text, "mNAV 2.00");
    }

    [TestMethod]
    public async Task Tool_FiltersByNameOrTicker()
    {
        var tool = new GetBitcoinTreasuryCompaniesTool(new FakeTreasuries(Company("Strategy", "MSTR.US", 853_500m), Company("Metaplanet", "3350.T", 44_000m)));

        var byName = await tool.InvokeAsync(ToolArguments.Parse("{\"company\":\"meta\"}"));
        var byTicker = await tool.InvokeAsync(ToolArguments.Parse("{\"company\":\"MSTR\"}"));
        var missing = await tool.InvokeAsync(ToolArguments.Parse("{\"company\":\"Tesla\"}"));

        StringAssert.Contains(byName, "Metaplanet");
        StringAssert.Contains(byTicker, "Strategy");
        Assert.AreEqual("There is no bitcoin treasury company matching 'Tesla'.", missing);
    }

    private sealed class FakeTreasuries(params BitcoinTreasuryCompanyDay[] rows) : IBitcoinTreasuryCompanies
    {
        public IReadOnlyList<BitcoinTreasuryCompanyDay> History => rows;
    }
}
