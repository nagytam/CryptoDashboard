using CryptoDashboard.Localization;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the language the visitor chose in this browser's localStorage. Nothing is sent to the server.
/// </summary>
public sealed class LanguageStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.language";

    /// <summary>The stored language code, or the default when none is stored or storage is unavailable.</summary>
    public async Task<string> LoadAsync()
    {
        try
        {
            return Languages.Normalize(await js.InvokeAsync<string?>("localStorage.getItem", StorageKey));
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the app still works in the default language.
            return Languages.Default;
        }
    }

    /// <summary>Stores the language in this browser. Returns false when the browser refuses to store it.</summary>
    public async Task<bool> SaveAsync(string code)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, Languages.Normalize(code));
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }
}
