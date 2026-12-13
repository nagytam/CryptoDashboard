using System.Text;
using System.Text.Json;
using CryptoDashboard.Application.Assistant;

namespace CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;

/// <summary>
/// Translates the chat contract to Chrome's Prompt API, which takes one system prompt and one prompt and
/// has no function calling. Tools are described in the system prompt, the conversation (including earlier
/// tool calls and their results) is flattened into a transcript, and a reply that is a JSON object with a
/// <c>tool_calls</c> array is turned back into tool calls.
/// </summary>
internal static class GeminiNanoPrompt
{
    /// <summary>
    /// Characters of conversation sent per prompt. Gemini Nano has a small context window, and the
    /// oldest turns are what gets dropped when a long conversation outgrows it.
    /// </summary>
    internal const int TranscriptBudget = 6000;

    /// <summary>Characters kept from one tool result, so a single large result cannot fill the window.</summary>
    internal const int ToolResultLimit = 1500;

    public static string BuildSystemPrompt(IReadOnlyList<ChatMessage> messages, IReadOnlyList<ToolDefinition> tools)
    {
        var text = new StringBuilder(messages.FirstOrDefault(message => message.Role == "system")?.Content ?? "");

        if (tools.Count == 0)
        {
            return text.ToString();
        }

        text.AppendLine().AppendLine()
            .AppendLine("You can call tools to look up data. To call tools, reply with ONLY this JSON object and nothing else:")
            .AppendLine("{\"tool_calls\": [{\"name\": \"<tool name>\", \"arguments\": {<arguments>}}]}")
            .AppendLine("Call only the tools listed below, and only with the arguments they name. The tool results will then appear in the conversation, and you answer from them.")
            .AppendLine("When no tool is needed, answer in plain text instead.")
            .AppendLine()
            .AppendLine("Tools:");

        foreach (var tool in tools)
        {
            text.Append("- ").Append(tool.Name).Append(": ").AppendLine(tool.Description);

            foreach (var parameter in tool.Parameters)
            {
                var requirement = parameter.Required ? "required" : "optional";
                text.Append("    ").Append(parameter.Name).Append(" (").Append(parameter.JsonType).Append(", ").Append(requirement).Append("): ")
                    .AppendLine(parameter.Description);
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The conversation as plain lines, newest last. Older lines are dropped first when the transcript
    /// would exceed <see cref="TranscriptBudget"/>, but the latest line is always kept.
    /// </summary>
    public static string BuildConversation(IReadOnlyList<ChatMessage> messages)
    {
        var toolNames = messages
            .Where(message => message.ToolCalls is not null)
            .SelectMany(message => message.ToolCalls!)
            .ToDictionary(call => call.Id, call => call.Function.Name);

        var lines = new List<string>();

        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case "user":
                    lines.Add($"User: {message.Content}");
                    break;

                case "assistant" when message.ToolCalls is { Count: > 0 } calls:
                    if (!string.IsNullOrWhiteSpace(message.Content))
                    {
                        lines.Add($"Assistant: {message.Content}");
                    }

                    foreach (var function in calls.Select(call => call.Function))
                    {
                        lines.Add($"Assistant called tool {function.Name} with arguments {function.Arguments}");
                    }

                    break;

                case "assistant":
                    lines.Add($"Assistant: {message.Content}");
                    break;

                case "tool":
                    var name = message.ToolCallId is not null && toolNames.TryGetValue(message.ToolCallId, out var known)
                        ? known
                        : "unknown";
                    lines.Add($"Tool result from {name}: {Truncate(message.Content ?? "", ToolResultLimit)}");
                    break;
            }
        }

        var kept = new List<string>();
        var size = 0;

        for (var index = lines.Count - 1; index >= 0; index--)
        {
            if (kept.Count > 0 && size + lines[index].Length > TranscriptBudget)
            {
                break;
            }

            kept.Add(lines[index]);
            size += lines[index].Length;
        }

        kept.Reverse();
        kept.Add("Assistant:");
        return string.Join("\n", kept);
    }

    /// <summary>
    /// Reads a reply as tool calls when it is a JSON object with a non-empty <c>tool_calls</c> array;
    /// anything else is the answer in plain text.
    /// </summary>
    public static ChatMessage ParseReply(string text, IReadOnlyList<ToolDefinition> tools)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');

        if (tools.Count > 0 && start >= 0 && end > start)
        {
            try
            {
                using var document = JsonDocument.Parse(text[start..(end + 1)]);

                if (document.RootElement.TryGetProperty("tool_calls", out var calls)
                    && calls.ValueKind == JsonValueKind.Array
                    && calls.GetArrayLength() > 0)
                {
                    var toolCalls = new List<ToolCall>();

                    foreach (var call in calls.EnumerateArray())
                    {
                        if (!call.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String)
                        {
                            continue;
                        }

                        var argumentsText = !call.TryGetProperty("arguments", out var arguments)
                            || arguments.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
                                ? "{}"
                                : ArgumentsText(arguments);

                        toolCalls.Add(new ToolCall(
                            $"call_{Guid.NewGuid():N}",
                            new ToolCallFunction(nameElement.GetString()!, argumentsText)));
                    }

                    if (toolCalls.Count > 0)
                    {
                        return new ChatMessage("assistant", null, toolCalls);
                    }
                }
            }
            catch (JsonException)
            {
                // Not JSON after all: the reply is an answer in plain text.
            }
        }

        return new ChatMessage("assistant", text.Trim());
    }

    private static string ArgumentsText(JsonElement arguments) =>
        arguments.ValueKind == JsonValueKind.String ? arguments.GetString() ?? "{}" : arguments.GetRawText();

    private static string Truncate(string text, int limit) =>
        text.Length <= limit ? text : text[..limit] + "…";
}
