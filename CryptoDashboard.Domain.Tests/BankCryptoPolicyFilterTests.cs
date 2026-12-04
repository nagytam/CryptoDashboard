using CryptoDashboard.Domain.Banks;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BankCryptoPolicyFilterTests
{
    private static readonly BankCryptoPolicy[] Banks =
    [
        new(1, "Bank A", "CHN", "China", 100m, BankCryptoStance.Restricted, "a"),
        new(2, "Bank B", "USA", "United States", 90m, BankCryptoStance.Limited, "b"),
        new(3, "Bank C", "USA", "United States", 80m, BankCryptoStance.Active, "c"),
        new(4, "Bank D", "FRA", "France", 70m, BankCryptoStance.Exploring, "d"),
        new(5, "Bank E", "CHN", "China", 60m, BankCryptoStance.Active, "e"),
    ];

    [TestMethod]
    public void Apply_WithoutFilters_KeepsEveryBankInRankOrder()
    {
        var ranks = BankCryptoPolicyFilter.Apply(Banks, null, null).Select(b => b.Rank).ToArray();

        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5 }, ranks);
    }

    [TestMethod]
    public void Apply_WithACountry_KeepsOnlyThatCountrysBanks()
    {
        var ranks = BankCryptoPolicyFilter.Apply(Banks, null, "USA").Select(b => b.Rank).ToArray();

        CollectionAssert.AreEqual(new[] { 2, 3 }, ranks);
    }

    [TestMethod]
    public void Apply_WithACountryAndAStance_KeepsBanksMatchingBoth()
    {
        var ranks = BankCryptoPolicyFilter.Apply(Banks, BankCryptoStance.Active, "CHN").Select(b => b.Rank).ToArray();

        CollectionAssert.AreEqual(new[] { 5 }, ranks);
    }

    [TestMethod]
    public void Apply_WithACountryWithNoMatchingBank_KeepsNothing()
    {
        var banks = BankCryptoPolicyFilter.Apply(Banks, BankCryptoStance.Limited, "FRA");

        Assert.AreEqual(0, banks.Count());
    }

    [TestMethod]
    public void Countries_ListsEachHomeCountryOnceOrderedByName()
    {
        var countries = BankCryptoPolicyFilter.Countries(Banks);

        CollectionAssert.AreEqual(
            new[] { ("CHN", "China"), ("FRA", "France"), ("USA", "United States") },
            countries.ToArray());
    }
}
