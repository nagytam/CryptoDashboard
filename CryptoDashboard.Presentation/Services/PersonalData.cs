using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoDashboard.Domain.Alerts;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.JSInterop;

namespace CryptoDashboard.Services;

/// <summary>
/// The holdings and the price alerts of this visitor. They are kept in this browser's localStorage,
/// one JSON document per list, and never sent to the server. The lists are held in memory once loaded, so every
/// part of the app reads the same copy; each change raises <see cref="Changed"/>.
/// </summary>
public sealed class PersonalData(IJSRuntime js)
{
    private const string HoldingsKey = "cryptodashboard.holdings";
    private const string AlertsKey = "cryptodashboard.alerts";
    private const string PortfolioAlertsKey = "cryptodashboard.portfolio-alerts";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private bool _loaded;

    public IReadOnlyList<Holding> Holdings { get; private set; } = [];

    public IReadOnlyList<PriceAlert> Alerts { get; private set; } = [];

    public IReadOnlyList<PortfolioAlert> PortfolioAlerts { get; private set; } = [];

    /// <summary>Raised after any of the lists changes, whether or not the browser kept the change.</summary>
    public event Action? Changed;

    /// <summary>Reads the two lists once. Later calls do nothing. Entries that fail validation are dropped.</summary>
    public async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        Holdings = (await ReadAsync<Holding>(HoldingsKey))
            .Where(holding => HoldingRules.Check(holding).Count == 0)
            .ToList();
        Alerts = (await ReadAsync<PriceAlert>(AlertsKey))
            .Where(PriceAlerts.IsValid)
            .ToList();
        PortfolioAlerts = (await ReadAsync<PortfolioAlert>(PortfolioAlertsKey))
            .Where(CryptoDashboard.Domain.Alerts.PortfolioAlerts.IsValid)
            .ToList();
        Changed?.Invoke();
    }

    /// <summary>Replaces the holdings and stores them. Returns false when the browser refuses to store them.</summary>
    public Task<bool> SetHoldingsAsync(IReadOnlyList<Holding> holdings) =>
        SaveAsync(HoldingsKey, holdings, list => Holdings = list);

    public Task<bool> SetAlertsAsync(IReadOnlyList<PriceAlert> alerts) =>
        SaveAsync(AlertsKey, alerts, list => Alerts = list);

    public Task<bool> SetPortfolioAlertsAsync(IReadOnlyList<PortfolioAlert> alerts) =>
        SaveAsync(PortfolioAlertsKey, alerts, list => PortfolioAlerts = list);

    /// <summary>
    /// Sets the list in memory first, so the app shows the change at once, then stores it. A refused store is
    /// reported by the return value; the change still holds until the page is reloaded.
    /// </summary>
    private async Task<bool> SaveAsync<T>(string key, IReadOnlyList<T> items, Action<IReadOnlyList<T>> apply)
    {
        var copy = items.ToList();
        apply(copy);
        Changed?.Invoke();

        try
        {
            await js.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(copy, Options));
            return true;
        }
        catch (JSException)
        {
            return false;
        }
    }

    private async Task<List<T>> ReadAsync<T>(string key)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return [];
            }

            return JsonSerializer.Deserialize<List<T>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            // Stored data that cannot be read is treated as empty; the next change replaces it.
            return [];
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the lists start empty.
            return [];
        }
    }
}
