using CryptoDashboard.Services;
using Microsoft.JSInterop;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class PersonalDataTests
{
    private const string HoldingsKey = "cryptodashboard.holdings";
    private const string HoldingsBackupKey = "cryptodashboard.holdings.backup";

    [TestMethod]
    public async Task LoadAsync_StoredTextThatCannotBeRead_IsBackedUpAndNotOverwrittenByLoading()
    {
        var storage = new FakeLocalStorage();
        storage.Items[HoldingsKey] = "not json";
        var data = new PersonalData(storage);

        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.AreEqual("not json", storage.Items[HoldingsBackupKey]);
        Assert.AreEqual("not json", storage.Items[HoldingsKey]);
    }

    [TestMethod]
    public async Task LoadAsync_StoredTextThatCannotBeRead_SetsHasRecoveredData()
    {
        var storage = new FakeLocalStorage();
        storage.Items[HoldingsKey] = "not json";
        var data = new PersonalData(storage);

        await data.LoadAsync();

        Assert.IsTrue(data.HasRecoveredData);
    }

    [TestMethod]
    public async Task LoadAsync_NothingStored_DoesNotSetHasRecoveredData()
    {
        var data = new PersonalData(new FakeLocalStorage());

        await data.LoadAsync();

        Assert.IsFalse(data.HasRecoveredData);
    }

    [TestMethod]
    public async Task LoadAsync_NothingStored_WritesNoBackup()
    {
        var storage = new FakeLocalStorage();
        var data = new PersonalData(storage);

        await data.LoadAsync();

        Assert.AreEqual(0, data.Holdings.Count);
        Assert.IsFalse(storage.Items.ContainsKey(HoldingsBackupKey));
    }

    [TestMethod]
    public async Task LoadAsync_ExistingBackup_IsKept()
    {
        var storage = new FakeLocalStorage();
        storage.Items[HoldingsKey] = "not json";
        storage.Items[HoldingsBackupKey] = "the first copy";
        var data = new PersonalData(storage);

        await data.LoadAsync();

        Assert.AreEqual("the first copy", storage.Items[HoldingsBackupKey]);
    }

    /// <summary>An in-memory stand-in for the two localStorage calls the service makes.</summary>
    private sealed class FakeLocalStorage : IJSRuntime
    {
        public Dictionary<string, string> Items { get; } = [];

#pragma warning disable BL0016 // The fake answers in memory; no real JS interop call is made, so try/catch guarding does not apply.
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => Answer<TValue>(Items, identifier, args);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
            Answer<TValue>(Items, identifier, args);
#pragma warning restore BL0016

        private static ValueTask<TValue> Answer<TValue>(Dictionary<string, string> items, string identifier, object?[]? args)
        {
            switch (identifier)
            {
                case "localStorage.getItem":
                    var key = (string)args![0]!;
                    return ValueTask.FromResult((TValue)(object?)(items.TryGetValue(key, out var value) ? value : null)!);
                case "localStorage.setItem":
                    items[(string)args![0]!] = (string)args[1]!;
                    return ValueTask.FromResult((TValue)(object?)null!);
                default:
                    throw new InvalidOperationException($"Unexpected JavaScript call: {identifier}");
            }
        }
    }
}
