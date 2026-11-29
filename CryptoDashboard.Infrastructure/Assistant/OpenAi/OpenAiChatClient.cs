using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CryptoDashboard.Application.Assistant;

namespace CryptoDashboard.Infrastructure.Assistant.OpenAi;

/// <summary>Sends one chat completion request to an OpenAI-compatible endpoint.</summary>
public sealed class OpenAiChatClient(HttpClient http, GeminiNanoSettings settings) : IChatCompletionClient
{
    public string Description => $"{settings.Model} at {settings.Endpoint}";

    public bool RunsInBrowser => false;

    /// <summary>The endpoint is not probed; a failed request is reported when the question is asked.</summary>
    public Task<string> GetAvailabilityAsync() => Task.FromResult("available");

    public async Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        var request = new OpenAiRequest(
            settings.Model,
            messages.Select(OpenAiMapping.ToWire).ToList(),
            tools.Count == 0 ? null : tools.Select(OpenAiMapping.ToWire).ToList(),
            settings.Temperature);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, settings.Endpoint.TrimEnd('/') + "/chat/completions")
        {
            Content = JsonContent.Create(request, options: OpenAiJson.Options),
        };

        if (!string.IsNullOrEmpty(settings.ApiKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.ApiKey);
        }

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var excerpt = body.Length > 300 ? body[..300] + "…" : body;
            throw new InvalidOperationException(CryptoDashboard.Application.Localization.Messages.F(
                "The model endpoint answered {0}: {1}", (int)response.StatusCode, excerpt));
        }

        var parsed = JsonSerializer.Deserialize<OpenAiResponse>(body, OpenAiJson.Options);
        if (parsed is not { Choices.Count: > 0 })
        {
            throw new InvalidOperationException(CryptoDashboard.Application.Localization.Messages.T(
                "The model endpoint returned no choices."));
        }

        return OpenAiMapping.FromWire(parsed.Choices[0].Message);
    }
}
