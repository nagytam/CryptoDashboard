using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CryptoDashboard.Assistant;

/// <summary>Sends one chat completion request to an OpenAI-compatible endpoint.</summary>
public sealed class OpenAiChatClient(HttpClient http, GeminiNanoOptions options) : IChatCompletionClient
{
    public async Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        var request = new ChatCompletionRequest(
            options.Model,
            messages,
            tools.Count == 0 ? null : tools,
            options.Temperature);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, options.Endpoint.TrimEnd('/') + "/chat/completions")
        {
            Content = JsonContent.Create(request, options: OpenAiJson.Options),
        };

        if (!string.IsNullOrEmpty(options.ApiKey))
        {
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);
        }

        using var response = await http.SendAsync(httpRequest, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var excerpt = body.Length > 300 ? body[..300] + "…" : body;
            throw new InvalidOperationException($"The model endpoint answered {(int)response.StatusCode}: {excerpt}");
        }

        var parsed = JsonSerializer.Deserialize<ChatCompletionResponse>(body, OpenAiJson.Options);
        if (parsed is not { Choices.Count: > 0 })
        {
            throw new InvalidOperationException("The model endpoint returned no choices.");
        }

        return parsed.Choices[0].Message;
    }
}
