using System.Text.Json;

namespace CryptoDashboard.Application.Assistant;

/// <summary>One argument a tool takes. <see cref="JsonType"/> is a JSON schema type: "string" or "integer".</summary>
public sealed record AiToolParameter(string Name, string JsonType, string Description, bool Required = true);

/// <summary>
/// Something the model can ask the app to do. Each tool is one class registered in the container;
/// <see cref="AssistantService"/> offers all of them to the model and runs whichever it calls.
/// </summary>
public interface IAiTool
{
    /// <summary>Lower case with underscores, e.g. "get_price_change".</summary>
    string Name { get; }

    /// <summary>Written for the model: it decides from this whether and when to call the tool.</summary>
    string Description { get; }

    IReadOnlyList<AiToolParameter> Parameters { get; }

    /// <summary>
    /// Runs the tool. The result is given to the model as the tool's answer, so it should be plain
    /// text that reads as an answer. Problems with the arguments are reported as text too, so the
    /// model can correct itself.
    /// </summary>
    Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments);
}

public static class ToolArguments
{
    /// <summary>Parses the model's argument text. Malformed JSON yields no arguments, which the tool reports.</summary>
    public static IReadOnlyDictionary<string, JsonElement> Parse(string json)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
        {
            return result;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return result;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                result[property.Name] = property.Value.Clone();
            }
        }
        catch (JsonException)
        {
            // Treated as no arguments.
        }

        return result;
    }

    public static string? GetString(IReadOnlyDictionary<string, JsonElement> arguments, string name) =>
        arguments.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    /// <summary>Models sometimes send numbers as text, so both forms are accepted.</summary>
    public static int? GetInt(IReadOnlyDictionary<string, JsonElement> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt32(out var number) => number,
            JsonValueKind.String when int.TryParse(value.GetString(), out var parsed) => parsed,
            _ => null,
        };
    }
}
