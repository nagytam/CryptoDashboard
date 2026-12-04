using CryptoDashboard.Domain.Banks;
using CryptoDashboard.Infrastructure.Banks;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class EmbeddedBankCryptoPoliciesTests
{
    private static BankCryptoPolicyList List =>
        new EmbeddedBankCryptoPolicies().For(BankCryptoPolicySources.TopBanks.Name)
        ?? throw new InvalidOperationException("The top banks list is not embedded.");

    [TestMethod]
    public void TheListHoldsTheTop50BanksInRankOrder()
    {
        var banks = List.Banks;

        Assert.AreEqual(50, banks.Count);
        CollectionAssert.AreEqual(Enumerable.Range(1, 50).ToArray(), banks.Select(b => b.Rank).ToArray());
    }

    [TestMethod]
    public void TotalAssetsFallAsTheRankRises()
    {
        var assets = List.Banks.Select(b => b.TotalAssetsUsdBn).ToArray();

        for (var i = 1; i < assets.Length; i++)
        {
            Assert.IsTrue(assets[i - 1] >= assets[i], $"Rank {i + 1} has more assets than rank {i}.");
        }
    }

    [TestMethod]
    public void EveryBankHasAUniqueNameAndAThreeLetterCountryCode()
    {
        var banks = List.Banks;

        Assert.AreEqual(banks.Count, banks.Select(b => b.Name).Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(banks.All(b => b.Code.Length == 3 && b.Code.All(char.IsUpper)));
        Assert.IsTrue(banks.All(b => b.Summary.Length > 0));
    }

    [TestMethod]
    public void EveryStanceOfTheLegendHasAtLeastOneBank()
    {
        var stances = List.Banks.Select(b => b.Stance).ToHashSet();

        foreach (var stance in Enum.GetValues<BankCryptoStance>())
        {
            Assert.IsTrue(stances.Contains(stance), $"No bank has the stance {stance}.");
        }
    }

    [TestMethod]
    public void ChineseStateBanksAreRestrictedByTheMainlandRules()
    {
        var chinese = List.Banks.Where(b => b.Code == "CHN");

        Assert.IsTrue(chinese.All(b => b.Stance == BankCryptoStance.Restricted));
    }

    [TestMethod]
    public void TheSourceIsTheOnlyOneAndAnUnknownNameHasNoList()
    {
        CollectionAssert.AreEqual(new[] { BankCryptoPolicySources.TopBanks.Name }, BankCryptoPolicySources.All.Select(s => s.Name).ToArray());
        Assert.IsNull(new EmbeddedBankCryptoPolicies().For("Nope"));
    }
}
