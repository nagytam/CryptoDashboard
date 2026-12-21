using System.Text.Json;
using System.Text.Json.Nodes;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Prices;
using TNagy.Blazor.BrowserAI.Chat;

namespace CryptoDashboard.Services;

/// <summary>
/// Offers one of the application's tools (<see cref="IAiTool"/>) to the browser model. The package describes tools in
/// its own shape, so this adapter translates the schema and the arguments. Before each call it sets the daily price
/// source chosen in Settings, which the price tools read; a failing tool is reported to the model as text, so the
/// model can correct itself.
/// </summary>
public sealed class AiToolBridge(IAiTool tool, ActiveDailySource activeSource, SettingsStore settings) : IBrowserTool
{
    public string Name => tool.Name;

    public string Description => tool.Description;

    public string ArgumentsSchema => Schema(tool.Parameters);

    public async Task<string> InvokeAsync(JsonElement arguments, CancellationToken ct)
    {
        try
        {
            activeSource.Name = (await settings.LoadAsync()).DailySource;
            var json = arguments.ValueKind == JsonValueKind.Object ? arguments.GetRawText() : "{}";
            return await tool.InvokeAsync(ToolArguments.Parse(json));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return $"The tool '{tool.Name}' failed: {exception.Message}";
        }
    }

    /// <summary>The JSON schema of the arguments, as the package writes it into the model's instructions.</summary>
    public static string Schema(IReadOnlyList<AiToolParameter> parameters)
    {
        var properties = new JsonObject();
        foreach (var parameter in parameters)
        {
            properties[parameter.Name] = new JsonObject
            {
                ["type"] = parameter.JsonType,
                ["description"] = parameter.Description,
            };
        }

        var required = new JsonArray(parameters
            .Where(parameter => parameter.Required)
            .Select(parameter => (JsonNode?)JsonValue.Create(parameter.Name))
            .ToArray());

        return new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["required"] = required,
        }.ToJsonString();
    }
}
