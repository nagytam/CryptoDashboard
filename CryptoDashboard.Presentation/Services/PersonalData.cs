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
    private const string TargetsKey = "cryptodashboard.targets";
    private const string IncomeKey = "cryptodashboard.income";
    private const string BackupSuffix = ".backup";

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private bool _loaded;

    /// <summary>
    /// True when a stored list could not be read in full during <see cref="LoadAsync"/>. The unreadable text was copied to
    /// a backup key before any save, so nothing is lost, but the page shows only the entries that could be read.
    /// </summary>
    public bool HasRecoveredData { get; private set; }

    public IReadOnlyList<Holding> Holdings { get; private set; } = [];

    public IReadOnlyList<PriceAlert> Alerts { get; private set; } = [];

    public IReadOnlyList<PortfolioAlert> PortfolioAlerts { get; private set; } = [];

    /// <summary>The target share of each holding that a rebalance works towards.</summary>
    public IReadOnlyList<PortfolioTarget> Targets { get; private set; } = [];

    /// <summary>The income the holdings have paid.</summary>
    public IReadOnlyList<IncomeEntry> Income { get; private set; } = [];

    /// <summary>Raised after any of the lists changes, whether or not the browser kept the change.</summary>
    public event Action? Changed;

    /// <summary>
    /// Reads the two lists once. Later calls do nothing. Entries that fail validation are dropped from memory, and
    /// the stored text they came from is first copied to a backup key, so the next save cannot lose it.
    /// </summary>
    public async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        Holdings = await LoadListAsync<Holding>(HoldingsKey, holding => HoldingRules.Check(holding).Count == 0);
        Alerts = await LoadListAsync<PriceAlert>(AlertsKey, PriceAlerts.IsValid);
        PortfolioAlerts = await LoadListAsync<PortfolioAlert>(
            PortfolioAlertsKey, CryptoDashboard.Domain.Alerts.PortfolioAlerts.IsValid);
        Targets = await LoadListAsync<PortfolioTarget>(TargetsKey, target => target.Percent is >= 0m and <= 100m);
        Income = await LoadListAsync<IncomeEntry>(IncomeKey, entry => entry.Amount > 0m);
        Changed?.Invoke();
    }

    private async Task<List<T>> LoadListAsync<T>(string key, Func<T, bool> isValid)
    {
        var (items, raw) = await ReadAsync<T>(key);
        if (raw is null)
        {
            return [];
        }

        if (items is null)
        {
            HasRecoveredData = true;
            await BackupAsync(key, raw);
            return [];
        }

        var valid = items.Where(isValid).ToList();
        if (valid.Count < items.Count)
        {
            HasRecoveredData = true;
            await BackupAsync(key, raw);
        }

        return valid;
    }

    /// <summary>
    /// Copies the stored text to "key.backup" unless a backup already exists. The first backup is kept, because it
    /// holds the data as it was before any entry was dropped.
    /// </summary>
    private async Task BackupAsync(string key, string raw)
    {
        var backupKey = key + BackupSuffix;
        try
        {
            var existing = await js.InvokeAsync<string?>("localStorage.getItem", backupKey);
            if (existing is null)
            {
                await js.InvokeVoidAsync("localStorage.setItem", backupKey, raw);
            }
        }
        catch (JSException)
        {
            // Storage is blocked; nothing can be backed up and the lists still load.
        }
    }

    /// <summary>Replaces the holdings and stores them. Returns false when the browser refuses to store them.</summary>
    public Task<bool> SetHoldingsAsync(IReadOnlyList<Holding> holdings) =>
        SaveAsync(HoldingsKey, holdings, list => Holdings = list);

    public Task<bool> SetAlertsAsync(IReadOnlyList<PriceAlert> alerts) =>
        SaveAsync(AlertsKey, alerts, list => Alerts = list);

    public Task<bool> SetPortfolioAlertsAsync(IReadOnlyList<PortfolioAlert> alerts) =>
        SaveAsync(PortfolioAlertsKey, alerts, list => PortfolioAlerts = list);

    public Task<bool> SetTargetsAsync(IReadOnlyList<PortfolioTarget> targets) =>
        SaveAsync(TargetsKey, targets, list => Targets = list);

    public Task<bool> SetIncomeAsync(IReadOnlyList<IncomeEntry> entries) =>
        SaveAsync(IncomeKey, entries, list => Income = list);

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

    /// <summary>
    /// Returns the parsed list and the stored text. The list is null when the text cannot be parsed; the text is null
    /// when nothing is stored or storage is blocked.
    /// </summary>
    private async Task<(List<T>? Items, string? Raw)> ReadAsync<T>(string key)
    {
        try
        {
            var json = await js.InvokeAsync<string?>("localStorage.getItem", key);
            if (string.IsNullOrWhiteSpace(json))
            {
                return ([], null);
            }

            return (JsonSerializer.Deserialize<List<T>>(json, Options) ?? [], json);
        }
        catch (JsonException)
        {
            // Stored data that cannot be read is backed up before the next change replaces it.
            return (null, await ReadRawAsync(key));
        }
        catch (JSException)
        {
            // Browser storage is blocked (for example in private modes): the lists start empty.
            return ([], null);
        }
    }

    private async Task<string?> ReadRawAsync(string key)
    {
        try
        {
            return await js.InvokeAsync<string?>("localStorage.getItem", key);
        }
        catch (JSException)
        {
            return null;
        }
    }
}
