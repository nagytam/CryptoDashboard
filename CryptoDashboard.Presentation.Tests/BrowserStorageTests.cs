#pragma warning disable BL0016 // The fakes below throw JSException on purpose to simulate blocked storage; they are not real JS interop calls.
using CryptoDashboard.Application.Settings;
using CryptoDashboard.Domain.Alerts;
using CryptoDashboard.Domain.Portfolio;
using CryptoDashboard.Localization;
using CryptoDashboard.Services;
using Microsoft.JSInterop;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

/// <summary>
/// An in-memory stand-in for the browser's localStorage and for the analytics module. It records what the app
/// stores, and it can refuse storage the way a private window does.
/// </summary>
internal sealed class FakeBrowser : IJSRuntime
{
    public Dictionary<string, string> Storage { get; } = new(StringComparer.Ordinal);

    /// <summary>When true, every localStorage call fails with a <see cref="JSException"/>.</summary>
    public bool StorageBlocked { get; set; }

    /// <summary>When true, importing the analytics module fails with a <see cref="JSException"/>.</summary>
    public bool ModuleMissing { get; set; }

    public FakeAnalyticsModule Module { get; } = new();

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, System.Threading.CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        switch (identifier)
        {
            case "localStorage.getItem":
                RequireStorage();
                return Result<TValue>(Storage.TryGetValue((string)args![0]!, out var stored) ? stored : null);

            case "localStorage.setItem":
                RequireStorage();
                Storage[(string)args![0]!] = (string)args[1]!;
                return Result<TValue>(null);

            case "import":
                if (ModuleMissing)
                {
                    throw new JSException("The analytics module could not be loaded.");
                }

                return Result<TValue>(Module);

            default:
                throw new InvalidOperationException($"Unexpected JavaScript call: {identifier}");
        }
    }

    private void RequireStorage()
    {
        if (StorageBlocked)
        {
            throw new JSException("Storage is blocked.");
        }
    }

    private static ValueTask<TValue> Result<TValue>(object? value) =>
        ValueTask.FromResult(value is null ? default! : (TValue)value);
}

internal sealed class FakeAnalyticsModule : IJSObjectReference
{
    public int LoadCount { get; private set; }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, System.Threading.CancellationToken cancellationToken, object?[]? args) =>
        InvokeAsync<TValue>(identifier, args);

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        if (identifier == "loadAnalytics")
        {
            LoadCount++;
        }

        return ValueTask.FromResult<TValue>(default!);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

[TestClass]
public class PersonalDataStorageTests
{
    private const string HoldingsKey = "cryptodashboard.holdings";
    private const string AlertsKey = "cryptodashboard.alerts";

    private FakeBrowser _browser = null!;

    [TestInitialize]
    public void Start() => _browser = new FakeBrowser();

    private static Holding Holding(string symbol, decimal amount) =>
        new(Guid.NewGuid(), symbol, amount, null, null, null);

    [TestMethod]
    public async Task Load_WithNothingStored_StartsEmpty()
    {
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.AreEqual(0, data.Alerts.Count);
    }

    [TestMethod]
    public async Task Load_DropsHoldingsThatFailValidation_AndKeepsTheStoredTextAsABackup()
    {
        var valid = Holding("BTCUSDT", 0.5m);
        var invalid = Holding("BTCUSDT", -1m);
        var seeded = new FakeBrowser();
        await new PersonalData(seeded).SetHoldingsAsync([valid, invalid]);
        var original = seeded.Storage[HoldingsKey];
        _browser.Storage[HoldingsKey] = original;
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual(1, data.Holdings.Count);
        Assert.AreEqual(valid.Id, data.Holdings[0].Id);
        Assert.AreEqual(original, _browser.Storage[HoldingsKey + ".backup"]);
    }

    [TestMethod]
    public async Task Load_DropsAlertsWithoutAPositiveThreshold()
    {
        var kept = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Above, 100m);
        var dropped = new PriceAlert(Guid.NewGuid(), "BTCUSDT", AlertDirection.Below, 0m);
        var seeded = new FakeBrowser();
        await new PersonalData(seeded).SetAlertsAsync([kept, dropped]);
        _browser.Storage[AlertsKey] = seeded.Storage[AlertsKey];
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual(1, data.Alerts.Count);
        Assert.AreEqual(kept.Id, data.Alerts[0].Id);
    }

    [TestMethod]
    public async Task Load_WithUnreadableJson_StartsEmptyAndKeepsTheTextAsABackup()
    {
        _browser.Storage[HoldingsKey] = "{ not json";
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.AreEqual("{ not json", _browser.Storage[HoldingsKey + ".backup"]);
    }

    [TestMethod]
    public async Task Load_KeepsTheFirstBackup()
    {
        _browser.Storage[HoldingsKey] = "{ not json";
        _browser.Storage[HoldingsKey + ".backup"] = "the first backup";
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual("the first backup", _browser.Storage[HoldingsKey + ".backup"]);
    }

    [TestMethod]
    public async Task Load_WhenStorageIsBlocked_StartsEmptyAndDoesNotThrow()
    {
        _browser.StorageBlocked = true;
        var data = new PersonalData(_browser);

        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.AreEqual(0, data.Alerts.Count);
    }

    [TestMethod]
    public async Task Load_RunsOnlyOnce()
    {
        var data = new PersonalData(_browser);
        await data.LoadAsync();

        var seeded = new FakeBrowser();
        await new PersonalData(seeded).SetHoldingsAsync([Holding("SOLUSDT", 1m)]);
        _browser.Storage[HoldingsKey] = seeded.Storage[HoldingsKey];
        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
    }

    [TestMethod]
    public async Task SetHoldings_StoresTheListAndRaisesChanged()
    {
        var data = new PersonalData(_browser);
        await data.LoadAsync();
        var changes = 0;
        data.Changed += () => changes++;
        var holding = Holding("ETHUSDT", 2.5m);

        var stored = await data.SetHoldingsAsync([holding]);

        Assert.IsTrue(stored);
        Assert.AreEqual(holding.Id, data.Holdings[0].Id);
        StringAssert.Contains(_browser.Storage[HoldingsKey], "ETHUSDT");
        Assert.AreEqual(1, changes);
    }

    [TestMethod]
    public async Task SetHoldings_ThenANewInstance_ReadsTheSameHoldings()
    {
        var holding = Holding("ETHUSDT", 2.5m);
        var first = new PersonalData(_browser);
        await first.LoadAsync();
        await first.SetHoldingsAsync([holding]);

        var second = new PersonalData(_browser);
        await second.LoadAsync();

        Assert.AreEqual(1, second.Holdings.Count);
        Assert.AreEqual(holding, second.Holdings[0]);
    }

    [TestMethod]
    public async Task SetHoldings_WhenStorageIsBlocked_ReportsRefusalButKeepsTheChangeInMemory()
    {
        var data = new PersonalData(_browser);
        await data.LoadAsync();
        _browser.StorageBlocked = true;
        var holding = Holding("BTCUSDT", 1m);

        var stored = await data.SetHoldingsAsync([holding]);

        Assert.IsFalse(stored);
        Assert.AreEqual(holding.Id, data.Holdings[0].Id);
        Assert.IsFalse(_browser.Storage.ContainsKey(HoldingsKey));
    }
}

[TestClass]
public class SettingsStoreTests
{
    private const string StorageKey = "cryptodashboard.settings";

    private FakeBrowser _browser = null!;

    [TestInitialize]
    public void Start() => _browser = new FakeBrowser();

    [TestMethod]
    public async Task Load_WithNothingStored_ReturnsTheDefaults()
    {
        var settings = await new SettingsStore(_browser).LoadAsync();

        Assert.AreEqual(AppSettings.Defaults, settings);
    }

    [TestMethod]
    public async Task SaveThenLoad_RoundTripsTheSettings()
    {
        var store = new SettingsStore(_browser);
        var chosen = AppSettings.Normalize(["ETHUSDT"], "Yahoo Finance", "Binance", "FRED", "FRED", "FRED", "Crypto regulation survey");

        var saved = await store.SaveAsync(chosen);
        var loaded = await store.LoadAsync();

        Assert.IsTrue(saved);
        // Compared field by field: the coin list is not a value type, so the record's own equality does not apply.
        CollectionAssert.AreEqual(chosen.Coins.ToArray(), loaded.Coins.ToArray());
        Assert.AreEqual(chosen.DailySource, loaded.DailySource);
        Assert.AreEqual(chosen.RealtimeSource, loaded.RealtimeSource);
        Assert.AreEqual(chosen.MoneySupplySource, loaded.MoneySupplySource);
        Assert.AreEqual(chosen.NationalDebtSource, loaded.NationalDebtSource);
        Assert.AreEqual(chosen.InflationSource, loaded.InflationSource);
        Assert.AreEqual(chosen.RegulationSource, loaded.RegulationSource);
    }

    [TestMethod]
    public async Task Load_WithAnUnknownSourceName_FallsBackToTheDefaultSource()
    {
        _browser.Storage[StorageKey] = "{\"Coins\":[\"BTCUSDT\"],\"DailySource\":\"No such source\"}";

        var settings = await new SettingsStore(_browser).LoadAsync();

        Assert.AreEqual(AppSettings.Defaults.DailySource, settings.DailySource);
        CollectionAssert.AreEqual(new[] { "BTCUSDT" }, settings.Coins.ToArray());
    }

    [TestMethod]
    public async Task Load_MigratesTheLegacyDataSourceList()
    {
        _browser.Storage[StorageKey] = "{\"DataSources\":[\"Yahoo Finance\",\"Binance\"]}";

        var settings = await new SettingsStore(_browser).LoadAsync();

        Assert.AreEqual("Yahoo Finance", settings.DailySource);
        Assert.AreEqual("Binance", settings.RealtimeSource);
    }

    [TestMethod]
    public async Task Load_WithUnreadableJson_ReturnsTheDefaults()
    {
        _browser.Storage[StorageKey] = "not json at all";

        var settings = await new SettingsStore(_browser).LoadAsync();

        Assert.AreEqual(AppSettings.Defaults, settings);
    }

    [TestMethod]
    public async Task Load_WhenStorageIsBlocked_ReturnsTheDefaults()
    {
        _browser.StorageBlocked = true;

        var settings = await new SettingsStore(_browser).LoadAsync();

        Assert.AreEqual(AppSettings.Defaults, settings);
    }

    [TestMethod]
    public async Task Save_WhenStorageIsBlocked_ReturnsFalse()
    {
        _browser.StorageBlocked = true;

        var saved = await new SettingsStore(_browser).SaveAsync(AppSettings.Defaults);

        Assert.IsFalse(saved);
    }
}

[TestClass]
public class AnalyticsConsentStorageTests
{
    private const string StorageKey = "cryptodashboard.analytics";

    private FakeBrowser _browser = null!;

    [TestInitialize]
    public void Start() => _browser = new FakeBrowser();

    [TestMethod]
    public async Task Load_WithNoChoiceStored_IsNull()
    {
        var consent = new AnalyticsConsent(_browser);

        Assert.IsNull(await consent.LoadAsync());
    }

    [TestMethod]
    [DataRow("allowed", true)]
    [DataRow("declined", false)]
    [DataRow("something else", null)]
    public async Task Load_ReadsTheStoredChoice(string stored, bool? expected)
    {
        _browser.Storage[StorageKey] = stored;

        Assert.AreEqual(expected, await new AnalyticsConsent(_browser).LoadAsync());
    }

    [TestMethod]
    public async Task Load_WhenStorageIsBlocked_IsNull()
    {
        _browser.StorageBlocked = true;

        Assert.IsNull(await new AnalyticsConsent(_browser).LoadAsync());
    }

    [TestMethod]
    public async Task Allow_StoresTheChoiceAndLoadsAnalyticsOnce()
    {
        var consent = new AnalyticsConsent(_browser);

        var stored = await consent.ChooseAsync(true);
        await consent.ApplyAsync();

        Assert.IsTrue(stored);
        Assert.AreEqual("allowed", _browser.Storage[StorageKey]);
        Assert.IsTrue(consent.Choice);
        Assert.AreEqual(1, _browser.Module.LoadCount);
    }

    [TestMethod]
    public async Task Decline_StoresTheChoiceAndLoadsNothing()
    {
        var consent = new AnalyticsConsent(_browser);

        await consent.ChooseAsync(false);

        Assert.AreEqual("declined", _browser.Storage[StorageKey]);
        Assert.IsFalse(consent.Choice);
        Assert.AreEqual(0, _browser.Module.LoadCount);
    }

    [TestMethod]
    public async Task NoChoice_LoadsNothing()
    {
        await new AnalyticsConsent(_browser).ApplyAsync();

        Assert.AreEqual(0, _browser.Module.LoadCount);
    }

    [TestMethod]
    public async Task Allow_WhenTheModuleCannotLoad_DoesNotThrow()
    {
        _browser.ModuleMissing = true;
        var consent = new AnalyticsConsent(_browser);

        await consent.ChooseAsync(true);

        Assert.AreEqual(0, _browser.Module.LoadCount);
    }

    [TestMethod]
    public async Task Allow_WhenStorageIsBlocked_ReportsRefusalAndStillAppliesTheChoice()
    {
        _browser.StorageBlocked = true;
        var consent = new AnalyticsConsent(_browser);

        var stored = await consent.ChooseAsync(true);

        Assert.IsFalse(stored);
        Assert.IsTrue(consent.Choice);
        Assert.AreEqual(1, _browser.Module.LoadCount);
    }
}

[TestClass]
public class LanguageStoreTests
{
    private const string StorageKey = "cryptodashboard.language";

    private FakeBrowser _browser = null!;

    [TestInitialize]
    public void Start() => _browser = new FakeBrowser();

    [TestMethod]
    public async Task Load_WithNothingStored_IsNull()
    {
        Assert.IsNull(await new LanguageStore(_browser).LoadStoredAsync());
    }

    [TestMethod]
    public async Task Save_StoresTheNormalisedCode()
    {
        var store = new LanguageStore(_browser);

        var saved = await store.SaveAsync("DE");

        Assert.IsTrue(saved);
        Assert.AreEqual("de", _browser.Storage[StorageKey]);
        Assert.AreEqual("de", await store.LoadStoredAsync());
    }

    [TestMethod]
    public async Task Save_AnUnsupportedCode_StoresEnglish()
    {
        await new LanguageStore(_browser).SaveAsync("xx");

        Assert.AreEqual(Languages.Default, _browser.Storage[StorageKey]);
    }

    [TestMethod]
    public async Task Load_WhenStorageIsBlocked_IsNull()
    {
        _browser.StorageBlocked = true;

        Assert.IsNull(await new LanguageStore(_browser).LoadStoredAsync());
    }

    [TestMethod]
    public async Task Save_WhenStorageIsBlocked_ReturnsFalse()
    {
        _browser.StorageBlocked = true;

        Assert.IsFalse(await new LanguageStore(_browser).SaveAsync("fr"));
    }
}
#pragma warning restore BL0016
