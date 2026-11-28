using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class GeminiNanoPromptTests
{
    private static readonly ToolDefinition LatestPrice = new(
        "get_latest_price",
        "Gets the latest candle of one coin.",
        [new AiToolParameter("symbol", "string", "Coin symbol such as BTC.")]);

    [TestMethod]
    public void SystemPrompt_WithoutTools_IsTheSystemMessageAsItIs()
    {
        var prompt = GeminiNanoPrompt.BuildSystemPrompt([ChatMessage.System("You answer questions.")], []);

        Assert.AreEqual("You answer questions.", prompt);
    }

    [TestMethod]
    public void SystemPrompt_DescribesEachToolAndItsArguments()
    {
        var prompt = GeminiNanoPrompt.BuildSystemPrompt([ChatMessage.System("Base.")], [LatestPrice]);

        StringAssert.StartsWith(prompt, "Base.");
        StringAssert.Contains(prompt, "{\"tool_calls\": [{\"name\": \"<tool name>\", \"arguments\": {<arguments>}}]}");
        StringAssert.Contains(prompt, "- get_latest_price: Gets the latest candle of one coin.");
        StringAssert.Contains(prompt, "    symbol (string, required): Coin symbol such as BTC.");
    }

    [TestMethod]
    public void Conversation_FlattensUsersAssistantsToolCallsAndResults()
    {
        var messages = new List<ChatMessage>
        {
            ChatMessage.System("ignored"),
            ChatMessage.User("What is BTC?"),
            new("assistant", null, [new ToolCall("c1", new ToolCallFunction("get_latest_price", "{\"symbol\":\"BTC\"}"))]),
            ChatMessage.ToolResult("c1", "close $121"),
            ChatMessage.ToolResult("unknown-id", "orphan result"),
            new("assistant", "It closed at $121."),
        };

        var conversation = GeminiNanoPrompt.BuildConversation(messages);

        Assert.AreEqual(
            string.Join("\n",
                "User: What is BTC?",
                "Assistant called tool get_latest_price with arguments {\"symbol\":\"BTC\"}",
                "Tool result from get_latest_price: close $121",
                "Tool result from unknown: orphan result",
                "Assistant: It closed at $121.",
                "Assistant:"),
            conversation);
    }

    [TestMethod]
    public void Conversation_TruncatesLongToolResults()
    {
        var longResult = new string('x', GeminiNanoPrompt.ToolResultLimit + 100);

        var conversation = GeminiNanoPrompt.BuildConversation([ChatMessage.ToolResult("none", longResult)]);

        Assert.AreEqual("Tool result from unknown: " + new string('x', GeminiNanoPrompt.ToolResultLimit) + "…\nAssistant:", conversation);
    }

    [TestMethod]
    public void Conversation_DropsTheOldestLinesFirst_WhenOverTheBudget()
    {
        var messages = Enumerable.Range(0, 200)
            .Select(index => ChatMessage.User($"question {index} " + new string('x', 100)))
            .ToList();

        var conversation = GeminiNanoPrompt.BuildConversation(messages);

        StringAssert.Contains(conversation, "question 199 ");
        Assert.IsFalse((conversation ?? "").Contains("question 0 "));
        StringAssert.EndsWith(conversation, "\nAssistant:");
        // The budget counts the text of each line, not the newlines between them.
        Assert.IsTrue(conversation.Length < GeminiNanoPrompt.TranscriptBudget + 200);
    }

    [TestMethod]
    public void Reply_WithToolCalls_BecomesToolCalls()
    {
        var reply = GeminiNanoPrompt.ParseReply(
            "{\"tool_calls\": [{\"name\": \"get_latest_price\", \"arguments\": {\"symbol\": \"BTC\"}}]}",
            [LatestPrice]);

        var call = Assert.ContainsSingle(reply.ToolCalls!);
        StringAssert.StartsWith(call.Id, "call_");
        Assert.AreEqual("get_latest_price", call.Function.Name);
        Assert.AreEqual("{\"symbol\": \"BTC\"}", call.Function.Arguments);
        Assert.IsNull(reply.Content);
    }

    [TestMethod]
    public void Reply_WithArgumentsAsText_IsTakenAsItIs()
    {
        var reply = GeminiNanoPrompt.ParseReply(
            "{\"tool_calls\": [{\"name\": \"get_latest_price\", \"arguments\": \"{\\\"symbol\\\":\\\"BTC\\\"}\"}]}",
            [LatestPrice]);

        Assert.AreEqual("{\"symbol\":\"BTC\"}", reply.ToolCalls![0].Function.Arguments);
    }

    [TestMethod]
    public void Reply_WithoutArguments_GetsAnEmptyObject()
    {
        var reply = GeminiNanoPrompt.ParseReply("{\"tool_calls\": [{\"name\": \"list_coins\"}]}", [LatestPrice]);

        Assert.AreEqual("{}", reply.ToolCalls![0].Function.Arguments);
    }

    [TestMethod]
    public void Reply_WithProseAroundTheJson_StillFindsTheToolCalls()
    {
        var reply = GeminiNanoPrompt.ParseReply(
            "Sure: {\"tool_calls\": [{\"name\": \"get_latest_price\", \"arguments\": {}}]} Thanks.",
            [LatestPrice]);

        Assert.AreEqual("get_latest_price", reply.ToolCalls![0].Function.Name);
    }

    [TestMethod]
    [DataRow("  The answer is 42.  ")]
    [DataRow("{\"answer\": 42}")]
    [DataRow("{\"tool_calls\": []}")]
    [DataRow("{\"tool_calls\": [")]
    public void Reply_OtherwiseIsPlainText(string text)
    {
        var reply = GeminiNanoPrompt.ParseReply(text, [LatestPrice]);

        Assert.IsNull(reply.ToolCalls);
        Assert.AreEqual(text.Trim(), reply.Content);
    }

    [TestMethod]
    public void Reply_IsPlainText_WhenNoToolsAreOffered()
    {
        var reply = GeminiNanoPrompt.ParseReply("{\"tool_calls\": [{\"name\": \"x\"}]}", []);

        Assert.IsNull(reply.ToolCalls);
        Assert.AreEqual("{\"tool_calls\": [{\"name\": \"x\"}]}", reply.Content);
    }
}
