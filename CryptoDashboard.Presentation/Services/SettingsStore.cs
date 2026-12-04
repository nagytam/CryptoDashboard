using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Prices;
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

            var stored = JsonSerializer.Deserialize<StoredSettings>(json);
            var legacy = stored?.DataSources ?? [];
            return AppSettings.Normalize(
                stored?.Coins,
                stored?.DailySource ?? FirstOfKind(legacy, DataSourceKind.Daily),
                stored?.RealtimeSource ?? FirstOfKind(legacy, DataSourceKind.Realtime),
                stored?.MoneySupplySource,
                stored?.NationalDebtSource,
                stored?.InflationSource,
                stored?.RegulationSource,
                stored?.RiskFreeRateSource,
                stored?.Pillar3aSource,
                stored?.BankCryptoPolicySource,
                stored?.PensionFundRateSource);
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
        var json = JsonSerializer.Serialize(new StoredSettings(
            settings.Coins,
            settings.DailySource,
            settings.RealtimeSource,
            settings.MoneySupplySource,
            settings.NationalDebtSource,
            settings.InflationSource,
            settings.RegulationSource,
            settings.RiskFreeRateSource,
            settings.Pillar3aSource,
            settings.BankCryptoPolicySource,
            settings.PensionFundRateSource,
            null));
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

    /// <summary>The first name of the given kind in a legacy list, or null when there is none.</summary>
    private static string? FirstOfKind(IReadOnlyList<string> names, DataSourceKind kind) =>
        names.FirstOrDefault(name => DataSources.Of(kind).Any(source => string.Equals(source.Name, name, StringComparison.Ordinal)));

    /// <summary>
    /// The shape of the stored JSON. Its own type, so the stored format can be read even if the record changes.
    /// <c>DataSources</c> is the list used before there were separate daily and realtime sources. It is read
    /// for migration only and never written. The money supply, national debt and inflation sources are missing from
    /// settings stored before they existed, and then read as null, which falls back to their defaults. The same goes
    /// for the regulation, the risk-free rate, the Säule 3a, the bank crypto policy and the pension fund rate sources.
    /// </summary>
    private sealed record StoredSettings(
        IReadOnlyList<string>? Coins,
        string? DailySource,
        string? RealtimeSource,
        string? MoneySupplySource,
        string? NationalDebtSource,
        string? InflationSource,
        string? RegulationSource,
        string? RiskFreeRateSource,
        string? Pillar3aSource,
        string? BankCryptoPolicySource,
        string? PensionFundRateSource,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string>? DataSources);
}
