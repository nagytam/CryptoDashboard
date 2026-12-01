using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the visitor's analytics choice in this browser's localStorage and loads Google Tag Manager only when it was
/// allowed. Nothing is sent to the server. Until a choice is made, no analytics script is loaded.
/// </summary>
public sealed class AnalyticsConsent(IJSRuntime js) : IAsyncDisposable
{
    private const string StorageKey = "cryptodashboard.analytics";
    private const string Allowed = "allowed";
    private const string Declined = "declined";

    private IJSObjectReference? _module;
    private bool _applied;

    /// <summary>The visitor's choice: true when allowed, false when declined, null when no choice was made yet.</summary>
    public bool? Choice { get; private set; }

    /// <summary>Reads the stored choice. Null when none is stored or storage is unavailable.</summary>
    public async Task<bool?> LoadAsync()
    {
        try
        {
            var stored = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            Choice = stored switch
            {
                Allowed => true,
                Declined => false,
                _ => null,
            };
        }
        catch (JSException)
        {
            // Browser storage is blocked: the visitor is asked again on each visit, and nothing is loaded meanwhile.
            Choice = null;
        }

        return Choice;
    }

    /// <summary>
    /// Stores the choice and applies it. Allowing loads Google Tag Manager at once. Declining stops nothing already
    /// loaded in this visit, so the change takes full effect after the page is reloaded.
    /// </summary>
    public async Task<bool> ChooseAsync(bool allowed)
    {
        Choice = allowed;
        var stored = true;
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, allowed ? Allowed : Declined);
        }
        catch (JSException)
        {
            stored = false;
        }

        await ApplyAsync();
        return stored;
    }

    /// <summary>Loads the analytics script once per page visit, and only when the choice is to allow it.</summary>
    public async Task ApplyAsync()
    {
        if (Choice != true || _applied)
        {
            return;
        }

        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/analytics.js");
            await _module.InvokeVoidAsync("loadAnalytics");
            _applied = true;
        }
        catch (JSException)
        {
            // The script could not be loaded: the site works without analytics.
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null)
        {
            await _module.DisposeAsync();
        }
    }
}
