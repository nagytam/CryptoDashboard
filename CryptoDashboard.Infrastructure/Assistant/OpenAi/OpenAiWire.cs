using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using CryptoDashboard.Application.Assistant;

namespace CryptoDashboard.Infrastructure.Assistant.OpenAi;

// The request and response shapes of OpenAI's chat completions API, which is what the endpoint
// speaks. Only the fields this app uses are modelled. The application never sees these types:
// OpenAiMapping converts them to and from the neutral application types.

internal sealed record OpenAiMessage(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("content")] string? Content,
    [property: JsonPropertyName("tool_calls")] IReadOnlyList<OpenAiToolCall>? ToolCalls = null,
    [property: JsonPropertyName("tool_call_id")] string? ToolCallId = null);

internal sealed record OpenAiToolCall(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] OpenAiFunctionCall Function);

internal sealed record OpenAiFunctionCall(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("arguments")] string Arguments);

internal sealed record OpenAiTool(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] OpenAiFunction Function);

internal sealed record OpenAiFunction(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] JsonObject Parameters);

internal sealed record OpenAiRequest(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<OpenAiMessage> Messages,
    [property: JsonPropertyName("tools")] IReadOnlyList<OpenAiTool>? Tools,
    [property: JsonPropertyName("temperature")] double Temperature);

internal sealed record OpenAiResponse([property: JsonPropertyName("choices")] IReadOnlyList<OpenAiChoice> Choices);

internal sealed record OpenAiChoice([property: JsonPropertyName("message")] OpenAiMessage Message);

internal static class OpenAiJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };
}

/// <summary>Converts between the application's chat types and the OpenAI wire shapes.</summary>
internal static class OpenAiMapping
{
    public static OpenAiMessage ToWire(ChatMessage message) => new(
        message.Role,
        message.Content,
        message.ToolCalls?.Select(call => new OpenAiToolCall(
            call.Id,
            "function",
            new OpenAiFunctionCall(call.Function.Name, call.Function.Arguments))).ToList(),
        message.ToolCallId);

    public static ChatMessage FromWire(OpenAiMessage message) => new(
        message.Role ?? "assistant",
        message.Content,
        message.ToolCalls?.Select(call => new ToolCall(
            call.Id,
            new ToolCallFunction(call.Function.Name, call.Function.Arguments))).ToList(),
        message.ToolCallId);

    /// <summary>Describes a tool in the function-calling shape of the OpenAI API, with a JSON schema for its arguments.</summary>
    public static OpenAiTool ToWire(ToolDefinition tool)
    {
        var properties = new JsonObject();
        var required = new JsonArray();

        foreach (var parameter in tool.Parameters)
        {
            properties[parameter.Name] = new JsonObject
            {
                ["type"] = parameter.JsonType,
                ["description"] = parameter.Description,
            };

            if (parameter.Required)
            {
                required.Add(parameter.Name);
            }
        }

        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = required,
        };

        return new OpenAiTool("function", new OpenAiFunction(tool.Name, tool.Description, schema));
    }
}
