using CryptoDashboard.Domain.Cryptography;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class CryptoAlgorithmTests
{
    [TestMethod]
    public void Catalog_SlugsAreUniqueAndUrlSafe()
    {
        var slugs = CryptoAlgorithmCatalog.All.Select(algorithm => algorithm.Slug).ToList();

        Assert.AreEqual(slugs.Count, slugs.Distinct(StringComparer.Ordinal).Count());
        foreach (var slug in slugs)
        {
            Assert.IsTrue(slug.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-'), slug);
        }
    }

    [TestMethod]
    public void Catalog_EveryCategoryHasAtLeastOneAlgorithm()
    {
        foreach (var category in Enum.GetValues<CryptoCategory>())
        {
            Assert.IsTrue(CryptoAlgorithmCatalog.All.Any(algorithm => algorithm.Category == category), category.ToString());
        }
    }

    [TestMethod]
    public void Catalog_SafeAlgorithmsHaveNoYearAndNoReplacement()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All.Where(algorithm => algorithm.Status == CryptoStatus.Safe))
        {
            Assert.IsNull(algorithm.StatusSince, algorithm.Slug);
            Assert.IsNull(algorithm.ReplacementSlug, algorithm.Slug);
        }
    }

    [TestMethod]
    public void Catalog_BrokenAndDeprecatedAlgorithmsHaveAYearAndAReplacement()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All.Where(algorithm => algorithm.Status != CryptoStatus.Safe))
        {
            Assert.IsNotNull(algorithm.StatusSince, algorithm.Slug);
            Assert.IsNotNull(algorithm.ReplacementSlug, algorithm.Slug);
        }
    }

    [TestMethod]
    public void Catalog_ReplacementsAreSafeAlgorithmsOfTheCatalog()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All.Where(algorithm => algorithm.ReplacementSlug is not null))
        {
            var replacement = CryptoAlgorithmCatalog.Find(algorithm.ReplacementSlug!);

            Assert.IsNotNull(replacement, algorithm.Slug);
            Assert.AreEqual(CryptoStatus.Safe, replacement!.Status, algorithm.Slug);
        }
    }

    [TestMethod]
    public void Catalog_StatusYearsAreNotInTheFuture()
    {
        foreach (var year in CryptoAlgorithmCatalog.All.Select(algorithm => algorithm.StatusSince).OfType<int>())
        {
            Assert.IsTrue(year is >= 1970 and <= 2026, year.ToString());
        }
    }

    [TestMethod]
    public void Catalog_IntroductionYearsAreInRangeAndBeforeTheStatusYear()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All)
        {
            Assert.IsTrue(algorithm.IntroducedYear is >= 1970 and <= 2026, algorithm.Slug);
            if (algorithm.StatusSince is { } year)
            {
                Assert.IsTrue(algorithm.IntroducedYear <= year, algorithm.Slug);
            }
        }
    }

    [TestMethod]
    public void Catalog_FindReturnsTheAlgorithmOrNull()
    {
        Assert.AreEqual("AES-256-GCM", CryptoAlgorithmCatalog.Find("aes-256-gcm")?.Name);
        Assert.IsNull(CryptoAlgorithmCatalog.Find("no-such-algorithm"));
    }

    [TestMethod]
    public void Catalog_PostQuantumStandardsAreMarkedSafeAgainstQuantum()
    {
        foreach (var algorithm in CryptoAlgorithmCatalog.All.Where(algorithm => algorithm.Category == CryptoCategory.PostQuantum && algorithm.Status == CryptoStatus.Safe))
        {
            Assert.AreEqual(QuantumSafety.Safe, algorithm.Quantum, algorithm.Slug);
        }
    }

    [TestMethod]
    public void Catalog_ShorBreaksPublicKeyAlgorithmsOfTodayAsVulnerable()
    {
        foreach (var slug in new[] { "rsa", "dsa", "ecdsa-p256", "ed25519", "ecdh-x25519" })
        {
            Assert.AreEqual(QuantumSafety.Vulnerable, CryptoAlgorithmCatalog.Find(slug)!.Quantum, slug);
        }
    }
}
