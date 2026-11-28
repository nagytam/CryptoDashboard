using System.Text.Json;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class AssistantServiceTests
{
    private static readonly CoinHistory Btc = new("BTCUSDT", "Bitcoin", []);
    private static readonly CoinHistory Eth = new("ETHUSDT", "Ethereum", []);

    private static AssistantService Create(IChatCompletionClient client, IEnumerable<IAiTool> tools, int maxRounds = 5) =>
        new(
            client,
            tools,
            new AssistantOptions { MaxToolRounds = maxRounds },
            new FakePriceHistory(Btc, Eth),
            new FixedClock(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)));

    private static ChatMessage ToolCallReply(string id, string name, string arguments) =>
        new("assistant", null, [new ToolCall(id, new ToolCallFunction(name, arguments))]);

    [TestMethod]
    public async Task PlainReply_IsReturnedTrimmed_AndKeptInTheHistory()
    {
        var client = new ScriptedChatClient(new ChatMessage("assistant", "  It is 42.  "));
        var history = new List<ChatMessage> { ChatMessage.User("price?") };

        var answer = await Create(client, []).AskAsync(history);

        Assert.AreEqual("It is 42.", answer);
        Assert.AreEqual(2, history.Count);
    }

    [TestMethod]
    public async Task EmptyReply_IsReportedAsSuch()
    {
        var client = new ScriptedChatClient(new ChatMessage("assistant", "   "));

        var answer = await Create(client, []).AskAsync([ChatMessage.User("price?")]);

        Assert.AreEqual("The model returned an empty answer.", answer);
    }

    [TestMethod]
    public async Task ToolCall_RunsWithItsArguments_AndItsResultGoesBackToTheModel()
    {
        var tool = new FakeTool("get_latest_price", args => Task.FromResult("symbol=" + ToolArguments.GetString(args, "symbol")));
        var client = new ScriptedChatClient(
            ToolCallReply("call_1", "get_latest_price", "{\"symbol\":\"BTC\"}"),
            new ChatMessage("assistant", "Done"));
        var called = new List<string>();
        var history = new List<ChatMessage> { ChatMessage.User("price?") };

        var answer = await Create(client, [tool]).AskAsync(history, called.Add);

        Assert.AreEqual("Done", answer);
        CollectionAssert.AreEqual(new[] { "get_latest_price" }, called);
        var result = history.Single(message => message.Role == "tool");
        Assert.AreEqual("call_1", result.ToolCallId);
        Assert.AreEqual("symbol=BTC", result.Content);
        Assert.AreEqual(2, client.Requests.Count);
    }

    [TestMethod]
    public async Task UnknownTool_TellsTheModelWhichToolsExist()
    {
        var client = new ScriptedChatClient(ToolCallReply("call_1", "nope", "{}"), new ChatMessage("assistant", "ok"));
        var history = new List<ChatMessage> { ChatMessage.User("q") };

        await Create(client, [new FakeTool("list_coins", _ => Task.FromResult("x"))]).AskAsync(history);

        Assert.AreEqual(
            "There is no tool named 'nope'. Available tools: list_coins.",
            history.Single(message => message.Role == "tool").Content);
    }

    [TestMethod]
    public async Task ToolFailure_IsReportedToTheModel_InsteadOfThrowing()
    {
        var tool = new FakeTool("broken", _ => throw new InvalidOperationException("boom"));
        var client = new ScriptedChatClient(ToolCallReply("call_1", "broken", "{}"), new ChatMessage("assistant", "ok"));
        var history = new List<ChatMessage> { ChatMessage.User("q") };

        await Create(client, [tool]).AskAsync(history);

        Assert.AreEqual("The tool 'broken' failed: boom", history.Single(message => message.Role == "tool").Content);
    }

    [TestMethod]
    public async Task TooManyToolRounds_StopsWithAMessage()
    {
        var tool = new FakeTool("t", _ => Task.FromResult("x"));
        var client = new ScriptedChatClient(ToolCallReply("c1", "t", "{}"), ToolCallReply("c2", "t", "{}"));
        var history = new List<ChatMessage> { ChatMessage.User("q") };

        var answer = await Create(client, [tool], maxRounds: 2).AskAsync(history);

        Assert.AreEqual(
            "The assistant stopped after 2 rounds of tool calls without an answer. Try a narrower question.",
            answer);
    }

    [TestMethod]
    public async Task SystemPrompt_NamesTodaysDateAndTheCoins()
    {
        var client = new ScriptedChatClient(new ChatMessage("assistant", "ok"));

        await Create(client, []).AskAsync([ChatMessage.User("q")]);

        var system = client.Requests[0][0];
        Assert.AreEqual("system", system.Role);
        StringAssert.Contains(system.Content, "Today is 2026-01-15.");
        StringAssert.Contains(system.Content, "Coins with price history: BTC, ETH.");
    }

    [TestMethod]
    public async Task ToolsAreOfferedToTheModel_ByName()
    {
        var client = new ScriptedChatClient(new ChatMessage("assistant", "ok"));
        var tool = new FakeTool("get_latest_price", _ => Task.FromResult("x"));

        await Create(client, [tool]).AskAsync([ChatMessage.User("q")]);

        CollectionAssert.AreEqual(new[] { "get_latest_price" }, client.ToolLists[0].Select(definition => definition.Name).ToArray());
    }
}

[TestClass]
public class ToolArgumentsTests
{
    [TestMethod]
    [DataRow("")]
    [DataRow("not json")]
    [DataRow("[1, 2]")]
    public void Parse_YieldsNoArguments_ForTextThatIsNotAJsonObject(string json)
    {
        Assert.IsEmpty(ToolArguments.Parse(json));
    }

    [TestMethod]
    public void Parse_IsCaseInsensitiveAboutNames()
    {
        var arguments = ToolArguments.Parse("{\"Symbol\":\"BTC\"}");

        Assert.AreEqual("BTC", ToolArguments.GetString(arguments, "symbol"));
    }

    [TestMethod]
    public void GetInt_AcceptsNumbersAndNumericText()
    {
        Assert.AreEqual(7, ToolArguments.GetInt(ToolArguments.Parse("{\"days\":7}"), "days"));
        Assert.AreEqual(7, ToolArguments.GetInt(ToolArguments.Parse("{\"days\":\"7\"}"), "days"));
        Assert.IsNull(ToolArguments.GetInt(ToolArguments.Parse("{\"days\":\"seven\"}"), "days"));
        Assert.IsNull(ToolArguments.GetInt(ToolArguments.Parse("{}"), "days"));
    }

    [TestMethod]
    public void GetString_IsNullWhenTheValueIsNotText()
    {
        Assert.IsNull(ToolArguments.GetString(ToolArguments.Parse("{\"symbol\":5}"), "symbol"));
    }
}
