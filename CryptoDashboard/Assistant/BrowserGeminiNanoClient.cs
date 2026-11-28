using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.JSInterop;

namespace CryptoDashboard.Assistant;

/// <summary>
/// Answers chat completions with Gemini Nano inside this browser, behind the same contract as the
/// HTTP OpenAI-compatible client.
/// </summary>
/// <remarks>
/// Chrome's Prompt API takes one system prompt and one prompt, and has no function calling. So this
/// client does the translation: tools are described in the system prompt, the conversation (including
/// earlier tool calls and their results) is flattened into a transcript, and a reply that is a JSON
/// object with a <c>tool_calls</c> array is turned back into OpenAI tool calls.
/// </remarks>
public sealed class BrowserGeminiNanoClient(IJSRuntime js) : IChatCompletionClient, IAsyncDisposable
{
    /// <summary>
    /// Characters of conversation sent per prompt. Gemini Nano has a small context window, and the
    /// oldest turns are what gets dropped when a long conversation outgrows it.
    /// </summary>
    private const int TranscriptBudget = 6000;

    /// <summary>Characters kept from one tool result, so a single large result cannot fill the window.</summary>
    private const int ToolResultLimit = 1500;

    private IJSObjectReference? _module;
    private DotNetObjectReference<BrowserGeminiNanoClient>? _self;
    private Func<double, Task>? _downloadProgress;

    private async Task<IJSObjectReference> ModuleAsync()
    {
        try
        {
            return _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/gemini-nano.js");
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException($"Could not load the Gemini Nano bridge: {exception.Message}", exception);
        }
    }

    /// <summary>"unavailable", "downloadable", "downloading" or "available", as Chrome reports it.</summary>
    public async Task<string> GetAvailabilityAsync()
    {
        try
        {
            var module = await ModuleAsync();
            return await module.InvokeAsync<string>("availability");
        }
        catch (Exception)
        {
            return "unavailable";
        }
    }

    /// <summary>Probes the browser and the Prompt API for the diagnostics page. Never throws.</summary>
    public async Task<BrowserModelDiagnostics> GetDiagnosticsAsync()
    {
        try
        {
            var module = await ModuleAsync();
            return await module.InvokeAsync<BrowserModelDiagnostics>("diagnostics");
        }
        catch (Exception exception)
        {
            return new BrowserModelDiagnostics { BridgeError = exception.Message };
        }
    }

    /// <summary>Sends a one-word prompt to the model to prove that it loads and answers.</summary>
    public async Task<BrowserModelTest> TestPromptAsync()
    {
        try
        {
            var module = await ModuleAsync();
            return await module.InvokeAsync<BrowserModelTest>("testPrompt");
        }
        catch (Exception exception)
        {
            return new BrowserModelTest { Ok = false, Error = exception.Message };
        }
    }

    /// <summary>Downloads Gemini Nano if needed. Must be called from a click handler.</summary>
    public async Task DownloadAsync(Func<double, Task> onProgress)
    {
        var module = await ModuleAsync();
        _downloadProgress = onProgress;
        _self ??= DotNetObjectReference.Create(this);

        try
        {
            await module.InvokeVoidAsync("download", _self);
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(exception.Message, exception);
        }
    }

    [JSInvokable]
    public Task OnDownloadProgress(double fraction) =>
        _downloadProgress?.Invoke(fraction) ?? Task.CompletedTask;

    public async Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = BuildSystemPrompt(messages, tools);
        var conversation = BuildConversation(messages);

        var module = await ModuleAsync();

        string text;
        try
        {
            text = await module.InvokeAsync<string>("prompt", cancellationToken, systemPrompt, conversation);
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(exception.Message, exception);
        }

        return ParseReply(text, tools);
    }

    private static string BuildSystemPrompt(IReadOnlyList<ChatMessage> messages, IReadOnlyList<ToolDefinition> tools)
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
            text.Append("- ").Append(tool.Function.Name).Append(": ").AppendLine(tool.Function.Description);

            var properties = tool.Function.Parameters["properties"] as JsonObject;
            if (properties is null || properties.Count == 0)
            {
                continue;
            }

            var required = (tool.Function.Parameters["required"] as JsonArray)?
                .Select(node => node?.GetValue<string>())
                .ToHashSet() ?? [];

            foreach (var (name, schema) in properties)
            {
                var type = schema?["type"]?.GetValue<string>() ?? "string";
                var description = schema?["description"]?.GetValue<string>() ?? "";
                var requirement = required.Contains(name) ? "required" : "optional";
                text.Append("    ").Append(name).Append(" (").Append(type).Append(", ").Append(requirement).Append("): ")
                    .AppendLine(description);
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The conversation as plain lines, newest last. Older lines are dropped first when the transcript
    /// would exceed <see cref="TranscriptBudget"/>, but the latest line is always kept.
    /// </summary>
    private static string BuildConversation(IReadOnlyList<ChatMessage> messages)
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

                    foreach (var call in calls)
                    {
                        lines.Add($"Assistant called tool {call.Function.Name} with arguments {call.Function.Arguments}");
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
    private static ChatMessage ParseReply(string text, IReadOnlyList<ToolDefinition> tools)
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
                                : arguments.ValueKind == JsonValueKind.String
                                    ? arguments.GetString() ?? "{}"
                                    : arguments.GetRawText();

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

    private static string Truncate(string text, int limit) =>
        text.Length <= limit ? text : text[..limit] + "…";

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The page went first.
            }
        }

        _self?.Dispose();
    }
}
