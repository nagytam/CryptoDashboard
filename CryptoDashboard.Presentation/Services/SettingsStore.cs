using System.Text.Json;
using CryptoDashboard.Application.Settings;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the settings in this browser's localStorage, as one JSON document. Nothing is sent to the server.
/// </summary>
public sealed class SettingsStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.settings";

    /// <summary>The stored settings, or the defaults when nothing valid is stored or storage is unavailable.</summary>
    public async Task<AppSettings> LoadAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return AppSettings.Defaults;
            }

            return AppSettings.Normalize(JsonSerializer.Deserialize<StoredSettings>(json)?.Coins);
        }
        catch (JsonException)
        {
            return AppSettings.Defaults;
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the app still works with the defaults.
            return AppSettings.Defaults;
        }
    }

    /// <summary>Stores the settings in this browser. Returns false when the browser refuses to store them.</summary>
    public async Task<bool> SaveAsync(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(new StoredSettings(settings.Coins));
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    /// <summary>The shape of the stored JSON. Its own type, so the stored format can be read even if the record changes.</summary>
    private sealed record StoredSettings(IReadOnlyList<string>? Coins);
}
