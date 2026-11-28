using System.Net;
using System.Net.Http.Headers;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Infrastructure.Assistant;
using CryptoDashboard.Infrastructure.Assistant.OpenAi;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class OpenAiChatClientTests
{
    /// <summary>Answers every request with the given status and body, and keeps the request for inspection.</summary>
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }

    private static GeminiNanoSettings Settings(string apiKey = "secret") => new()
    {
        Transport = GeminiNanoTransport.Http,
        Endpoint = "http://localhost:8080/v1/",
        ApiKey = apiKey,
        Model = "gemini-nano",
        Temperature = 0.5,
    };

    private static (OpenAiChatClient Client, StubHandler Handler) Create(HttpStatusCode status, string body, GeminiNanoSettings? settings = null)
    {
        var handler = new StubHandler(status, body);
        return (new OpenAiChatClient(new HttpClient(handler), settings ?? Settings()), handler);
    }

    private const string TextReply = "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"Hello there\"}}]}";

    [TestMethod]
    public async Task Completion_PostsToTheChatEndpoint_WithTheKeyModelAndTemperature()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TextReply);

        var reply = await client.CompleteAsync([ChatMessage.User("hi")], []);

        Assert.AreEqual("http://localhost:8080/v1/chat/completions", handler.Request!.RequestUri!.ToString());
        Assert.AreEqual(HttpMethod.Post, handler.Request.Method);
        Assert.AreEqual(new AuthenticationHeaderValue("Bearer", "secret"), handler.Request.Headers.Authorization);
        StringAssert.Contains(handler.RequestBody, "\"model\":\"gemini-nano\"");
        StringAssert.Contains(handler.RequestBody, "\"temperature\":0.5");
        Assert.AreEqual("assistant", reply.Role);
        Assert.AreEqual("Hello there", reply.Content);
    }

    [TestMethod]
    public async Task NoApiKey_SendsNoAuthorizationHeader()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TextReply, Settings(apiKey: ""));

        await client.CompleteAsync([ChatMessage.User("hi")], []);

        Assert.IsNull(handler.Request!.Headers.Authorization);
    }

    [TestMethod]
    public async Task Tools_AreSentInTheFunctionCallingShape()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TextReply);
        var tool = new ToolDefinition("get_price_change", "Change of a coin.",
        [
            new AiToolParameter("symbol", "string", "Coin symbol."),
            new AiToolParameter("days", "integer", "Days back.", Required: false),
        ]);

        await client.CompleteAsync([ChatMessage.User("q")], [tool]);

        StringAssert.Contains(handler.RequestBody, "\"tools\":[{\"type\":\"function\",\"function\":{\"name\":\"get_price_change\",\"description\":\"Change of a coin.\"");
        StringAssert.Contains(handler.RequestBody, "\"properties\":{\"symbol\":{\"type\":\"string\",\"description\":\"Coin symbol.\"},\"days\":{\"type\":\"integer\",\"description\":\"Days back.\"}}");
        StringAssert.Contains(handler.RequestBody, "\"required\":[\"symbol\"]");
    }

    [TestMethod]
    public async Task NoTools_OmitsTheToolsField()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TextReply);

        await client.CompleteAsync([ChatMessage.User("q")], []);

        Assert.IsFalse((handler.RequestBody ?? "").Contains("\"tools\""));
    }

    [TestMethod]
    public async Task ToolCallReply_IsReadAsToolCalls()
    {
        const string body = """
            {"choices":[{"message":{"role":"assistant","content":null,
              "tool_calls":[{"id":"call_9","type":"function","function":{"name":"list_coins","arguments":"{}"}}]}}]}
            """;
        var (client, _) = Create(HttpStatusCode.OK, body);

        var reply = await client.CompleteAsync([ChatMessage.User("q")], []);

        var call = Assert.ContainsSingle(reply.ToolCalls!);
        Assert.AreEqual("call_9", call.Id);
        Assert.AreEqual("list_coins", call.Function.Name);
        Assert.AreEqual("{}", call.Function.Arguments);
        Assert.IsNull(reply.Content);
    }

    [TestMethod]
    public async Task ToolCallsAndTheirResults_AreSentWithTheirIds()
    {
        var (client, handler) = Create(HttpStatusCode.OK, TextReply);
        var messages = new List<ChatMessage>
        {
            ChatMessage.User("q"),
            new("assistant", null, [new ToolCall("call_9", new ToolCallFunction("list_coins", "{}"))]),
            ChatMessage.ToolResult("call_9", "BTC (Bitcoin)"),
        };

        await client.CompleteAsync(messages, []);

        StringAssert.Contains(handler.RequestBody, "\"tool_calls\":[{\"id\":\"call_9\",\"type\":\"function\",\"function\":{\"name\":\"list_coins\",\"arguments\":\"{}\"}}]");
        StringAssert.Contains(handler.RequestBody, "\"role\":\"tool\",\"content\":\"BTC (Bitcoin)\",\"tool_call_id\":\"call_9\"");
    }

    [TestMethod]
    public async Task ErrorStatus_IsReportedWithAnExcerptOfTheBody()
    {
        var (client, _) = Create(HttpStatusCode.InternalServerError, "boom");

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            client.CompleteAsync([ChatMessage.User("q")], []));

        Assert.AreEqual("The model endpoint answered 500: boom", exception.Message);
    }

    [TestMethod]
    public async Task ReplyWithoutChoices_IsAnError()
    {
        var (client, _) = Create(HttpStatusCode.OK, "{\"choices\":[]}");

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            client.CompleteAsync([ChatMessage.User("q")], []));

        Assert.AreEqual("The model endpoint returned no choices.", exception.Message);
    }

    [TestMethod]
    public async Task DescribesItselfAsAnHttpModel_AndIsAlwaysAvailable()
    {
        var (client, _) = Create(HttpStatusCode.OK, TextReply);

        Assert.IsFalse(client.RunsInBrowser);
        Assert.AreEqual("gemini-nano at http://localhost:8080/v1/", client.Description);
        Assert.AreEqual("available", await client.GetAvailabilityAsync());
    }
}
