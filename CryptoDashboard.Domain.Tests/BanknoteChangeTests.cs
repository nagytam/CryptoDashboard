using CryptoDashboard.Domain.PaperMoney;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BanknoteChangeTests
{
    [TestMethod]
    public void Make_UsesTheFewestNotes()
    {
        var counts = BanknoteChange.Make(287, [1, 2, 5, 10, 20, 50, 100]);

        Assert.IsNotNull(counts);
        Assert.AreEqual(2, counts[100]);
        Assert.AreEqual(1, counts[50]);
        Assert.AreEqual(1, counts[20]);
        Assert.AreEqual(1, counts[10]);
        Assert.AreEqual(1, counts[5]);
        Assert.AreEqual(1, counts[2]);
        Assert.AreEqual(7, counts.Values.Sum());
    }

    [TestMethod]
    public void Make_FindsAnExactPaymentWhereGreedyWouldFail()
    {
        // Greedy takes a 5 first and cannot finish 6; 2 + 2 + 2 is exact.
        var counts = BanknoteChange.Make(6, [2, 5, 10]);

        Assert.IsNotNull(counts);
        Assert.AreEqual(3, counts[2]);
        Assert.IsFalse(counts.ContainsKey(5));
    }

    [TestMethod]
    public void Make_ReturnsNullWhenTheAmountCannotBePaidExactly()
    {
        Assert.IsNull(BanknoteChange.Make(15, [10, 20]));
        Assert.IsNull(BanknoteChange.Make(7, [2, 4]));
    }

    [TestMethod]
    public void Make_ZeroNeedsNoNotes()
    {
        var counts = BanknoteChange.Make(0, [5, 10]);

        Assert.IsNotNull(counts);
        Assert.AreEqual(0, counts.Count);
    }

    [TestMethod]
    public void Make_IgnoresZeroAndDuplicateDenominations()
    {
        var counts = BanknoteChange.Make(20, [0, 10, 10, 20]);

        Assert.IsNotNull(counts);
        Assert.AreEqual(1, counts[20]);
        Assert.AreEqual(1, counts.Count);
    }

    [TestMethod]
    public void Make_RejectsAmountsOutsideTheLimit()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => BanknoteChange.Make(-1, [1]));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => BanknoteChange.Make(BanknoteChange.MaxAmount + 1, [1]));
    }
}
