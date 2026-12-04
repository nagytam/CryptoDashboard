using CryptoDashboard.Infrastructure.Holders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class LargestHolderCsvTests
{
    [TestMethod]
    public void ReadRows_ReadsTheColumnsByName_AndTheEmptyLabelIsNull()
    {
        const string text = "Symbol;Source;Address;Balance;Label;Contract;AsOf\n" +
                            "XRP;XRPScan;rA;215496013;Ripple;false;2026-12-04\n" +
                            "ETH;Blockscout;0xB;94195520.7457;;true;2026-12-04\n";

        var rows = LargestHolderCsv.ReadRows(new StringReader(text));

        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual("XRP", rows[0].Symbol);
        Assert.AreEqual(215496013m, rows[0].Balance);
        Assert.AreEqual("Ripple", rows[0].Label);
        Assert.IsNull(rows[1].Label);
        Assert.IsTrue(rows[1].IsContract);
        Assert.AreEqual(new DateOnly(2026, 12, 4), rows[1].AsOf);
    }

    [TestMethod]
    public void ReadRows_AMissingColumn_IsAFormatError()
    {
        Assert.ThrowsExactly<FormatException>(() => LargestHolderCsv.ReadRows(new StringReader("Symbol;Address\nXRP;rA\n")));
    }

    [TestMethod]
    public void ReadRows_ARowWithTooFewValues_IsAFormatError()
    {
        const string text = "Symbol;Source;Address;Balance;Label;Contract;AsOf\nXRP;XRPScan\n";

        Assert.ThrowsExactly<FormatException>(() => LargestHolderCsv.ReadRows(new StringReader(text)));
    }
}

[TestClass]
public class EmbeddedLargestHoldersTests
{
    [TestMethod]
    public void Holders_CoverXrpAndEth_EachWithItsSourceAndAnAddress()
    {
        var holders = new EmbeddedLargestHolders().Holders;

        CollectionAssert.AreEquivalent(new[] { "XRP", "ETH" }, holders.Select(holder => holder.Symbol).ToArray());
        Assert.AreEqual(holders.Count, holders.Select(holder => holder.Symbol).Distinct().Count());
        Assert.IsTrue(holders.All(holder => !string.IsNullOrWhiteSpace(holder.Address)));
        Assert.IsTrue(holders.All(holder => holder.Balance > 0m));
        Assert.IsTrue(holders.All(holder => holder.AsOf != default));
    }
}
