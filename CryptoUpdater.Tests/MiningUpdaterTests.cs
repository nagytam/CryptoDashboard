using System.Text.Json;
using CryptoUpdater.Market;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class MiningUpdaterTests
{
    private static readonly DateOnly Today = new(2026, 12, 9);

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;

    [TestMethod]
    public void PoolRows_KeepsOnlyPoolsWithBlocks()
    {
        var pools = Json("""{"pools":[{"name":"AntPool","blockCount":208},{"name":"Idle","blockCount":0},{"name":"F2Pool","blockCount":148}]}""");

        var rows = MiningUpdater.PoolRows(Today, pools);

        Assert.AreEqual(2, rows.Count);
        CollectionAssert.AreEqual(new[] { "2026-12-09", "AntPool", "208" }, rows[0]);
        CollectionAssert.AreEqual(new[] { "2026-12-09", "F2Pool", "148" }, rows[1]);
    }

    [TestMethod]
    public void PoolRows_ReplacesASemicolonInAPoolName()
    {
        var pools = Json("""{"pools":[{"name":"Odd;Name","blockCount":1}]}""");

        Assert.AreEqual("Odd,Name", MiningUpdater.PoolRows(Today, pools)[0][1]);
    }

    [TestMethod]
    public void DifficultyRow_ConvertsTheRetargetTimeToADay()
    {
        // 1767268800000 ms is 2026-01-01 12:00 UTC.
        var difficulty = Json("""{"progressPercent":84.17,"difficultyChange":-6.2,"estimatedRetargetDate":1767268800000,"remainingBlocks":319,"previousRetarget":7.6}""");

        var row = MiningUpdater.DifficultyRow(Today, difficulty);

        CollectionAssert.AreEqual(new[] { "2026-12-09", "84.17", "-6.2", "319", "2026-01-01", "7.6" }, row);
    }
}
