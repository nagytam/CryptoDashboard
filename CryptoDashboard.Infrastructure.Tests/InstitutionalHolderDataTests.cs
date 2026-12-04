using CryptoDashboard.Infrastructure.Institutions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class InstitutionalHolderCsvTests
{
    [TestMethod]
    public void ReadRows_SkipsCommentsAndReadsColumnsByName()
    {
        const string text = "# a comment\n\nName;Type;Coin;Amount;AsOf;Source\n" +
                            "Acme;Company;BTC;100.5;2026-11-29;https://example.test/a\n";

        var rows = InstitutionalHolderCsv.ReadRows(new StringReader(text));

        var row = rows.Single();
        Assert.AreEqual("Acme", row.Name);
        Assert.AreEqual("Company", row.Type);
        Assert.AreEqual("BTC", row.Coin);
        Assert.AreEqual(100.5m, row.Amount);
        Assert.AreEqual(new DateOnly(2026, 11, 29), row.AsOf);
        Assert.AreEqual("https://example.test/a", row.SourceUrl);
    }

    [TestMethod]
    public void ReadRows_ARowWithTooFewValues_IsAFormatError()
    {
        const string text = "Name;Type;Coin;Amount;AsOf;Source\nAcme;Company\n";

        Assert.ThrowsExactly<FormatException>(() => InstitutionalHolderCsv.ReadRows(new StringReader(text)));
    }
}

[TestClass]
public class EmbeddedInstitutionalHoldersTests
{
    [TestMethod]
    public void Holders_HaveAStatedDateAndASourceForEveryRow()
    {
        var holders = new EmbeddedInstitutionalHolders().Holders;

        Assert.IsTrue(holders.Count > 0);
        Assert.IsTrue(holders.All(holder => holder.AsOf != default));
        Assert.IsTrue(holders.All(holder => holder.SourceUrl.StartsWith("https://", StringComparison.Ordinal)));
        Assert.IsTrue(holders.All(holder => holder.Type is "Company" or "ETF"));
        Assert.IsTrue(holders.All(holder => holder.Amount > 0m));
    }

    [TestMethod]
    public void Holders_AreLargestFirstWithinEachCoin()
    {
        var holders = new EmbeddedInstitutionalHolders().Holders;

        foreach (var group in holders.GroupBy(holder => holder.Coin))
        {
            var amounts = group.Select(holder => holder.Amount).ToArray();
            CollectionAssert.AreEqual(amounts.OrderByDescending(amount => amount).ToArray(), amounts);
        }
    }
}
