using CryptoDashboard.Application.AiModels;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Infrastructure.AiModels.GeminiNano;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class GeminiNanoAiModelTests
{
    private sealed class FakeBrowser(BrowserModelDiagnostics diagnostics) : IGeminiNanoBrowser
    {
        public string SelectedModelId { get; set; } = BrowserModelCatalog.DefaultId;
        public string? BootedModelId => null;
        public Task<BrowserModelDiagnostics> GetDiagnosticsAsync() => Task.FromResult(diagnostics);
        public Task<BrowserModelTest> TestPromptAsync() => Task.FromResult(new BrowserModelTest { Ok = true, Reply = "OK" });
        public Task BootAsync(string modelId, Func<double, string, Task> onProgress) => Task.CompletedTask;
        public Task StopAsync() => Task.CompletedTask;
        public Task DownloadAsync(Func<double, Task> onProgress) => Task.CompletedTask;
    }

    private static BrowserModelDiagnostics Desktop(string? availability, bool secure = true, bool promptApi = true) => new()
    {
        SecureContext = secure,
        Origin = "http://localhost",
        ChromeVersion = "138.0",
        Platform = "Linux",
        PromptApi = promptApi,
        Availability = availability,
    };

    private static async Task<AiModelStatus> StatusFor(BrowserModelDiagnostics diagnostics) =>
        await new GeminiNanoAiModel(new FakeBrowser(diagnostics)).GetStatusAsync();

    [TestMethod]
    public async Task Available_MarksEveryStepComplete()
    {
        var status = await StatusFor(Desktop("available"));

        Assert.AreEqual(AiModelAvailability.Available, status.Availability);
        Assert.IsTrue(status.Ready);
        Assert.IsTrue(status.Steps.All(step => step.Completed));
    }

    [TestMethod]
    public async Task Downloadable_CompletesOnlyTheStepsThatAreTrue()
    {
        var status = await StatusFor(Desktop("downloadable"));

        Assert.IsFalse(status.Ready);
        CollectionAssert.AreEqual(
            new[] { true, true, true, true, false },
            status.Steps.Select(step => step.Completed).ToArray());
    }

    [TestMethod]
    public async Task Insecure_PageIsNotCompleteAndSaysSo()
    {
        var status = await StatusFor(Desktop("unavailable", secure: false, promptApi: false));

        Assert.AreEqual(AiModelAvailability.Unavailable, status.Availability);
        Assert.IsFalse(status.Steps.Single(step => step.Id == "secure-context").Completed);
        Assert.IsFalse(status.Steps.Single(step => step.Id == "flags").Completed);
        StringAssert.Contains(status.Summary, "not a secure context");
    }

    [TestMethod]
    public async Task BridgeErrors_AreReportedAsStatusErrors()
    {
        var status = await StatusFor(new BrowserModelDiagnostics { BridgeError = "module not found" });

        CollectionAssert.AreEqual(new[] { "Browser reported: module not found" }, status.Errors.ToArray());
    }

    [TestMethod]
    public void Resolve_LeavesStepsAloneUntilTheModelIsReady()
    {
        var steps = new[] { new ActivationStep("a", "A", "", Completed: false) };

        Assert.IsFalse(ActivationChecklist.Resolve(steps, modelReady: false).Single().Completed);
        Assert.IsTrue(ActivationChecklist.Resolve(steps, modelReady: true).Single().Completed);
    }
}
