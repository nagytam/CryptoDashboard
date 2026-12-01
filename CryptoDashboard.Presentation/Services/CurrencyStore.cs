using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the currency the visitor converts to in this browser's localStorage. The converter and the portfolio page
/// share it, so a choice on one page holds on the other. Nothing is sent to the server.
/// </summary>
public sealed class CurrencyStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.currency";

    /// <summary>The stored currency code, or null when none is stored or storage is unavailable.</summary>
    public async Task<string?> LoadAsync()
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
        }
        catch (JSException)
        {
            return null;
        }
    }

    /// <summary>Stores the currency code. Returns false when the browser refuses to store it.</summary>
    public async Task<bool> SaveAsync(string currency)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, currency);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }
}
