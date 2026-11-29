using CryptoDashboard.Application.Assistant;
using Microsoft.JSInterop;

namespace CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;

/// <summary>
/// Answers chat completions with Gemini Nano inside this browser, through the JavaScript bridge in
/// wwwroot/js/gemini-nano.js. The prompt translation lives in <see cref="GeminiNanoPrompt"/>.
/// </summary>
public sealed class BrowserGeminiNanoClient(IJSRuntime js) : IChatCompletionClient, IGeminiNanoBrowser, IAsyncDisposable
{
    /// <summary>Path of the bridge module, relative to the app's base address.</summary>
    private const string BridgeModule = "./js/gemini-nano.js";

    private IJSObjectReference? _module;
    private DotNetObjectReference<BrowserGeminiNanoClient>? _self;
    private Func<double, Task>? _downloadProgress;

    public string Description => "Gemini Nano, in this browser";

    public bool RunsInBrowser => true;

    private async Task<IJSObjectReference> ModuleAsync()
    {
        try
        {
            return _module ??= await js.InvokeAsync<IJSObjectReference>("import", BridgeModule);
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(
                CryptoDashboard.Application.Localization.Messages.F("Could not load the Gemini Nano bridge: {0}", exception.Message),
                exception);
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

    /// <inheritdoc />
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

    /// <inheritdoc />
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

    /// <inheritdoc />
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
        var systemPrompt = GeminiNanoPrompt.BuildSystemPrompt(messages, tools);
        var conversation = GeminiNanoPrompt.BuildConversation(messages);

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

        return GeminiNanoPrompt.ParseReply(text, tools);
    }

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
