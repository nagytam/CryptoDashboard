using CryptoDashboard.Localization;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// The language the app is shown in, and the change to it. A change takes effect at once, without a page reload:
/// the app is drawn again from its root (see App.razor), so every text, including the ones read once when a page
/// starts, is shown in the new language.
/// </summary>
public sealed class LanguageState(LanguageStore store, IJSRuntime js) : IAsyncDisposable
{
    private IJSObjectReference? _module;

    /// <summary>Goes up on every change. The app's root is keyed on it, so a change draws the whole app again.</summary>
    public int Version { get; private set; }

    /// <summary>Raised after a change has been applied, so the root can be drawn again.</summary>
    public event Action? Changed;

    /// <summary>
    /// Stores the language, applies it and tells the app to draw again. Returns false, and changes nothing,
    /// when the browser refuses to store the language.
    /// </summary>
    public async Task<bool> ChangeAsync(string code)
    {
        var normalized = Languages.Normalize(code);
        if (!await store.SaveAsync(normalized))
        {
            return false;
        }

        Languages.Apply(normalized);
        await SetDocumentLanguageAsync(normalized);
        Version++;
        Changed?.Invoke();
        return true;
    }

    private async Task SetDocumentLanguageAsync(string code)
    {
        try
        {
            _module ??= await js.InvokeAsync<IJSObjectReference>("import", "./js/language.js");
            await _module.InvokeVoidAsync("setDocumentLanguage", code);
        }
        catch (JSException)
        {
            // The texts are shown in the new language either way; only the document's lang attribute is left as it was.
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
