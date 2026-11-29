using CryptoDashboard.Localization;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the language the visitor chose in this browser's localStorage. Nothing is sent to the server.
/// </summary>
public sealed class LanguageStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.language";

    /// <summary>The stored language code as written, or null when none is stored or storage is unavailable.</summary>
    public async Task<string?> LoadStoredAsync()
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the caller falls back to the browser language.
            return null;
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
