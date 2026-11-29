using System.Text.Json;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Prices;
using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Tests;

/// <summary>A chat model that answers from a script, and records what it was sent.</summary>
internal sealed class ScriptedChatClient(params ChatMessage[] replies) : IChatCompletionClient
{
    private readonly Queue<ChatMessage> _replies = new(replies);

    public List<IReadOnlyList<ChatMessage>> Requests { get; } = [];

    public List<IReadOnlyList<ToolDefinition>> ToolLists { get; } = [];

    public string Description => "scripted";

    public bool RunsInBrowser => false;

    public Task<string> GetAvailabilityAsync() => Task.FromResult("available");

    public Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        Requests.Add(messages.ToList());
        ToolLists.Add(tools);

        if (_replies.Count == 0)
        {
            throw new InvalidOperationException("The script has no reply left.");
        }

        return Task.FromResult(_replies.Dequeue());
    }
}

/// <summary>A tool whose behaviour is a delegate.</summary>
internal sealed class FakeTool(string name, Func<IReadOnlyDictionary<string, JsonElement>, Task<string>> run) : IAiTool
{
    public string Name => name;

    public string Description => $"Fake tool {name}.";

    public IReadOnlyList<AiToolParameter> Parameters => [new("symbol", "string", "Coin symbol.")];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments) => run(arguments);
}

internal sealed class FakePriceHistory(params CoinHistory[] coins) : IPriceHistory
{
    public IReadOnlyList<CoinHistory> Coins => coins;

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) => coins;

    public DateTime? LastUpdatedUtc => null;
}

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
