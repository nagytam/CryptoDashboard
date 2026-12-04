using System.Globalization;
using CryptoDashboard.Domain.Cryptography;
using CryptoDashboard.Localization;
using CryptoDashboard.Presentation.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class CryptoAlgorithmsTests
{
    private CultureInfo _previous = null!;

    [TestInitialize]
    public void Save() => _previous = CultureInfo.CurrentUICulture;

    [TestCleanup]
    public void Restore() => CultureInfo.CurrentUICulture = _previous;

    [TestMethod]
    public void EveryAlgorithm_HasACodeExample()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All)
        {
            var code = CryptoCodeExamples.For(algorithm.Slug);

            Assert.IsFalse(string.IsNullOrWhiteSpace(code), algorithm.Slug);
        }
    }

    [TestMethod]
    public void UnsafeAlgorithms_ShowTheExampleOfTheirReplacement()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All.Where(algorithm => algorithm.ReplacementSlug is not null))
        {
            Assert.AreEqual(
                CryptoCodeExamples.For(algorithm.ReplacementSlug!),
                CryptoCodeExamples.For(algorithm.Slug),
                algorithm.Slug);
        }
    }

    [TestMethod]
    public void Labels_TranslateIntoTheCurrentUiCulture()
    {
        Languages.Apply("de");
        Assert.AreEqual("Gebrochen", CryptoLabels.StatusLabel(CryptoStatus.Broken));
        Assert.AreEqual("Quantensicher", CryptoLabels.QuantumLabel(QuantumSafety.Safe));

        Languages.Apply("en");
        Assert.AreEqual("Broken", CryptoLabels.StatusLabel(CryptoStatus.Broken));
    }

    [TestMethod]
    public void CoinRoles_TranslateIntoTheCurrentUiCulture()
    {
        Languages.Apply("de");
        Assert.AreEqual("Signaturen", CryptoLabels.RoleLabel(CryptoCoinRole.Signatures));

        Languages.Apply("en");
        Assert.AreEqual("Hashing", CryptoLabels.RoleLabel(CryptoCoinRole.Hashing));
    }
}
