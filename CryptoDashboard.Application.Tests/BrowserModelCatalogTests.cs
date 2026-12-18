using CryptoDashboard.Application.AiModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class BrowserModelCatalogTests
{
    [TestMethod]
    public void DefaultModel_IsGeminiNanoOnThePromptApi()
    {
        var option = BrowserModelCatalog.Find(BrowserModelCatalog.DefaultId);

        Assert.IsNotNull(option);
        Assert.AreEqual(BrowserModelRuntimes.PromptApi, option.Runtime);
    }

    [TestMethod]
    public void Ids_AreUnique()
    {
        var ids = BrowserModelCatalog.All.Select(option => option.Id).ToList();

        Assert.AreEqual(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [TestMethod]
    public void EveryOption_UsesAKnownRuntime()
    {
        var known = new[] { BrowserModelRuntimes.PromptApi, BrowserModelRuntimes.WebLlm, BrowserModelRuntimes.Transformers };

        Assert.IsTrue(BrowserModelCatalog.All.All(option => known.Contains(option.Runtime)));
    }

    [TestMethod]
    public void Find_IsCaseSensitiveAndNullSafe()
    {
        Assert.IsNull(BrowserModelCatalog.Find(null));
        Assert.IsNull(BrowserModelCatalog.Find("GEMINI-NANO"));
        Assert.IsNotNull(BrowserModelCatalog.Find("gemini-nano"));
    }
}
