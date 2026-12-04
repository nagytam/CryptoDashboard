using System.Text;
using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Localization;
using CryptoDashboard.Application.Prices;

namespace CryptoDashboard.Application.Assistant;

/// <summary>
/// Answers questions about the price history. The model may call the registered <see cref="IAiTool"/>s;
/// each call's result goes back to the model until it writes an answer.
/// </summary>
public sealed class AssistantService(
    IChatCompletionClient client,
    IEnumerable<IAiTool> tools,
    AssistantOptions options,
    IPriceHistory prices,
    TimeProvider time)
{
    private readonly IReadOnlyList<ToolDefinition> _definitions = tools
        .Select(tool => new ToolDefinition(tool.Name, tool.Description, tool.Parameters))
        .ToList();

    private readonly Dictionary<string, IAiTool> _toolsByName = tools.ToDictionary(tool => tool.Name);

    /// <summary>
    /// Continues a conversation. <paramref name="history"/> holds every message after the system
    /// prompt, including the model's tool calls and their results, and is extended in place so the
    /// next question has the context.
    /// </summary>
    /// <param name="history">The conversation so far, ending with the user's latest question.</param>
    /// <param name="onToolCalled">Told the name of each tool as it runs, so the UI can show progress.</param>
    public async Task<string> AskAsync(
        List<ChatMessage> history,
        Action<string>? onToolCalled = null,
        CancellationToken cancellationToken = default)
    {
        for (var round = 0; round < options.MaxToolRounds; round++)
        {
            var messages = new List<ChatMessage>(history.Count + 1) { ChatMessage.System(BuildSystemPrompt()) };
            messages.AddRange(history);

            var reply = await client.CompleteAsync(messages, _definitions, cancellationToken);
            history.Add(reply);

            if (reply.ToolCalls is not { Count: > 0 } calls)
            {
                return reply.Content?.Trim() is { Length: > 0 } text ? text : Messages.T("The model returned an empty answer.");
            }

            foreach (var call in calls)
            {
                onToolCalled?.Invoke(call.Function.Name);
                var result = await RunToolAsync(call, cancellationToken);
                history.Add(ChatMessage.ToolResult(call.Id, result));
            }
        }

        return Messages.F(
            "The assistant stopped after {0} rounds of tool calls without an answer. Try a narrower question.",
            options.MaxToolRounds);
    }

    private async Task<string> RunToolAsync(ToolCall call, CancellationToken cancellationToken)
    {
        if (!_toolsByName.TryGetValue(call.Function.Name, out var tool))
        {
            return $"There is no tool named '{call.Function.Name}'. Available tools: {string.Join(", ", _toolsByName.Keys)}.";
        }

        try
        {
            var arguments = ToolArguments.Parse(call.Function.Arguments);
            return await tool.InvokeAsync(arguments);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return $"The tool '{tool.Name}' failed: {exception.Message}";
        }
    }

    private string BuildSystemPrompt()
    {
        var text = new StringBuilder()
            .AppendLine("You answer questions about the data of this dashboard: cryptocurrency prices in USD, live prices, price forecasts, " +
                        "the economy, exchange rates, stocks, large holders, crypto regulation, banks and Säule 3a rates.")
            .AppendLine("Use the tools for every price, date, figure, percentage or comparison. Do not guess or recall figures from memory.")
            .AppendLine("When a tool result has the numbers, quote them exactly, with their dates.")
            .AppendLine("If the tools do not cover the question, say so plainly.")
            .Append("Today is ").Append(PriceFormatting.Date(DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime))).Append(". ");

        var coins = string.Join(", ", prices.Coins.Select(coin => coin.CoinSymbol));
        text.Append("Coins with price history: ").Append(coins).Append('.');

        return text.ToString();
    }
}
