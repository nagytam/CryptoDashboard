using System.Text.Json;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// Keeps the holdings the visitor entered in this browser's localStorage, as one JSON document. Nothing is sent to the
/// server.
/// </summary>
public sealed class PortfolioStore(IJSRuntime js)
{
    private const string StorageKey = "cryptodashboard.portfolio";

    /// <summary>The stored holdings, or an empty list when none is stored, the stored data is invalid or storage is unavailable.</summary>
    public async Task<IReadOnlyList<Holding>> LoadAsync()
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            var stored = JsonSerializer.Deserialize<List<Holding>>(json) ?? [];
            return stored
                .Where(h => !string.IsNullOrWhiteSpace(h.Symbol) && h.Quantity > 0 && h.CostUsd is null or >= 0)
                .Select(h => h with { Symbol = h.Symbol.Trim().ToUpperInvariant() })
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
        catch (JSException)
        {
            return [];
        }
    }

    /// <summary>Stores the holdings in this browser. Returns false when the browser refuses to store them.</summary>
    public async Task<bool> SaveAsync(IReadOnlyList<Holding> holdings)
    {
        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", StorageKey, JsonSerializer.Serialize(holdings));
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }
}
