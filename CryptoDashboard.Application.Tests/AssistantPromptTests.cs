using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class AssistantPromptTests
{
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin", []);
    private static readonly CoinHistory Eth = new("ETHUSDT", "Ethereum", []);

    [TestMethod]
    public void Build_NamesTodaysDateAndTheCoins()
    {
        var prompt = AssistantPrompt.Build(
            new FakePriceHistory(Btc, Eth),
            new FixedClock(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));

        StringAssert.Contains(prompt, "Today is 2026-01-15.");
        StringAssert.Contains(prompt, "Coins with price history: BTC, ETH.");
    }

    [TestMethod]
    public void Build_TellsTheModelToUseTheToolsRatherThanRecall()
    {
        var prompt = AssistantPrompt.Build(new FakePriceHistory(), new FixedClock(DateTimeOffset.UnixEpoch));

        StringAssert.Contains(prompt, "Use the tools for every price");
        StringAssert.Contains(prompt, "Do not guess or recall figures from memory.");
    }
}
