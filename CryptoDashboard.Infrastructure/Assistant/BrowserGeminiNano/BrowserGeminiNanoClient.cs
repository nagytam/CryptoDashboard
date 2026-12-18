using System.Diagnostics;
using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Application.Localization;
using Microsoft.JSInterop;

namespace CryptoDashboard.Infrastructure.Assistant.BrowserGeminiNano;

/// <summary>
/// Answers chat completions with a model booted inside this browser, through the JavaScript bridge in
/// wwwroot/js/browser-model.js. Gemini Nano runs on the page; WebLLM and Transformers.js models run in a worker.
/// The prompt translation lives in <see cref="GeminiNanoPrompt"/>.
/// </summary>
public sealed class BrowserGeminiNanoClient(IJSRuntime js, GeminiNanoSettings settings) : IChatCompletionClient, IGeminiNanoBrowser, IAsyncDisposable
{
    /// <summary>Path of the bridge module, relative to the app's base address.</summary>
    private const string BridgeModule = "./js/browser-model.js";

    /// <summary>Keeps one boot at a time: the page's Boot button and the first question must not load two models.</summary>
    private readonly SemaphoreSlim _bootGate = new(1, 1);

    private IJSObjectReference? _module;
    private DotNetObjectReference<BrowserGeminiNanoClient>? _self;
    private Func<double, string, Task>? _progress;

    public string SelectedModelId { get; set; } = settings.BrowserModel;

    public string? BootedModelId { get; private set; }

    public string Description => Messages.F("{0}, in this browser", BrowserModelCatalog.Find(BootedModelId ?? SelectedModelId)?.Name ?? "Gemini Nano");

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
                Messages.F("Could not load the browser model bridge: {0}", exception.Message),
                exception);
        }
    }

    /// <summary>
    /// "available" when the model can answer now. Gemini Nano reports Chrome's word for it; a worker model is
    /// "available" as far as this page knows, since its boot reports the reason when it cannot start.
    /// </summary>
    public async Task<string> GetAvailabilityAsync()
    {
        if (ActiveRuntime() != BrowserModelRuntimes.PromptApi)
        {
            return "available";
        }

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
    public Task BootAsync(string modelId, Func<double, string, Task> onProgress) =>
        BootGatedAsync(modelId, onProgress, force: true);

    /// <inheritdoc />
    public Task DownloadAsync(Func<double, Task> onProgress) =>
        BootGatedAsync(BrowserModelCatalog.DefaultId, (fraction, _) => onProgress(fraction), force: true);

    /// <inheritdoc />
    public async Task StopAsync()
    {
        BootedModelId = null;
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("stop");
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(Messages.F("The browser could not stop the model: {0}", exception.Message), exception);
        }
    }

    /// <inheritdoc />
    public async Task<BrowserModelTest> TestPromptAsync()
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await EnsureBootedAsync(CancellationToken.None);
            var module = await ModuleAsync();
            var reply = await module.InvokeAsync<string>("ask", CancellationToken.None, new object[] { Turns(
                ("system", "You are a connectivity check."),
                ("user", "Reply with the single word OK.")) });
            return new BrowserModelTest
            {
                Ok = true,
                Reply = reply.Trim(),
                Milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            };
        }
        catch (Exception exception)
        {
            return new BrowserModelTest
            {
                Ok = false,
                Milliseconds = Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                Error = exception.Message,
            };
        }
    }

    [JSInvokable]
    public Task OnProgress(double fraction, string text) =>
        _progress?.Invoke(Math.Clamp(fraction, 0, 1), text) ?? Task.CompletedTask;

    /// <inheritdoc />
    public Task WarmUpAsync(CancellationToken cancellationToken = default) =>
        BootGatedAsync(SelectedModelId, null, force: false, cancellationToken);

    public async Task<ChatMessage> CompleteAsync(
        IReadOnlyList<ChatMessage> messages,
        IReadOnlyList<ToolDefinition> tools,
        CancellationToken cancellationToken = default)
    {
        var systemPrompt = GeminiNanoPrompt.BuildSystemPrompt(messages, tools);
        var conversation = GeminiNanoPrompt.BuildConversation(messages);

        await EnsureBootedAsync(cancellationToken);
        var module = await ModuleAsync();

        string text;
        try
        {
            text = await module.InvokeAsync<string>("ask", cancellationToken, new object[]
            {
                Turns(("system", systemPrompt), ("user", conversation)),
            });
        }
        catch (JSException exception)
        {
            throw new InvalidOperationException(exception.Message, exception);
        }

        return GeminiNanoPrompt.ParseReply(text, tools);
    }

    /// <summary>Boots the selected model unless one is booted already, so a question never waits on a second load.</summary>
    private Task EnsureBootedAsync(CancellationToken cancellationToken) =>
        BootGatedAsync(SelectedModelId, null, force: false, cancellationToken);

    private async Task BootGatedAsync(string modelId, Func<double, string, Task>? onProgress, bool force, CancellationToken cancellationToken = default)
    {
        if (BrowserModelCatalog.Find(modelId) is not { } option)
        {
            throw new InvalidOperationException(Messages.F("Unknown browser model: {0}", modelId));
        }

        await _bootGate.WaitAsync(cancellationToken);
        try
        {
            // Without force, a model that is booted already answers: only a boot with nothing loaded starts one.
            if (!force && BootedModelId is not null)
            {
                return;
            }

            var module = await ModuleAsync();
            _progress = onProgress;
            _self ??= DotNetObjectReference.Create(this);
            BootedModelId = null;

            try
            {
                await module.InvokeVoidAsync("boot", option.Runtime, option.Id, _self);
            }
            catch (JSException exception)
            {
                throw new InvalidOperationException(exception.Message, exception);
            }

            BootedModelId = option.Id;
        }
        finally
        {
            _progress = null;
            _bootGate.Release();
        }
    }

    /// <summary>The runtime of the booted model, or of the selected one before any boot.</summary>
    private string ActiveRuntime() =>
        BrowserModelCatalog.Find(BootedModelId ?? SelectedModelId)?.Runtime ?? BrowserModelRuntimes.PromptApi;

    private static object[] Turns(params (string Role, string Content)[] turns) =>
        turns.Select(turn => (object)new { role = turn.Role, content = turn.Content }).ToArray();

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("stop");
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // The page went first, and with it the model.
            }
        }

        _self?.Dispose();
        _bootGate.Dispose();
    }
}
