using CryptoDashboard.Infrastructure.BitcoinNetwork.Mempool;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class MempoolBlockParserTests
{
    // A block message in the shape of mempool.space's WebSocket and REST block object. Hand-written for the test,
    // not captured from the live server; the values are plausible but not a real block.
    private const string BlockMessage =
        """{"block":{"id":"00000000000000000001a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d5e6f7","height":900000,"version":536870912,"timestamp":1795940000,"tx_count":3120,"size":1650000,"weight":3990000,"extras":{"pool":{"id":1,"name":"ExamplePool","slug":"examplepool"},"totalFees":12345678,"reward":325000000}}}""";

    [TestMethod]
    public void Parse_ReadsANewBlockMessage()
    {
        var blocks = MempoolBlockParser.Parse(BlockMessage);

        var block = blocks.Single();
        Assert.AreEqual(900000L, block.Height);
        Assert.AreEqual("00000000000000000001a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d5e6f7", block.Hash);
        Assert.AreEqual(DateTimeOffset.FromUnixTimeSeconds(1795940000), block.Time);
        Assert.AreEqual(3120, block.TransactionCount);
        Assert.AreEqual(1650000L, block.SizeBytes);
        Assert.AreEqual(3990000L, block.Weight);
        Assert.AreEqual("ExamplePool", block.PoolName);
        Assert.AreEqual(12345678L, block.TotalFeesSats);
    }

    [TestMethod]
    public void Parse_ReadsAListOfRecentBlocks()
    {
        const string list = """{"blocks":[{"id":"aa","height":10,"timestamp":100,"tx_count":1,"size":300,"weight":1200},{"id":"bb","height":11,"timestamp":200,"tx_count":2,"size":400,"weight":1600}]}""";

        var blocks = MempoolBlockParser.Parse(list);

        CollectionAssert.AreEqual(new[] { 10L, 11L }, blocks.Select(block => block.Height).ToArray());
    }

    [TestMethod]
    public void Parse_LeavesTheOptionalFieldsEmptyWhenTheExplorerOmitsThem()
    {
        const string bare = """{"block":{"id":"cc","height":5,"timestamp":50}}""";

        var block = MempoolBlockParser.Parse(bare).Single();

        Assert.AreEqual(0, block.TransactionCount);
        Assert.AreEqual(0L, block.SizeBytes);
        Assert.IsNull(block.PoolName);
        Assert.IsNull(block.TotalFeesSats);
    }

    [TestMethod]
    public void Parse_SkipsABlockWithoutItsHashHeightOrTime()
    {
        const string incomplete = """{"block":{"height":5,"timestamp":50}}""";

        Assert.AreEqual(0, MempoolBlockParser.Parse(incomplete).Count);
    }

    [TestMethod]
    public void Parse_GivesNothingForAnotherMessage()
    {
        Assert.AreEqual(0, MempoolBlockParser.Parse("""{"mempoolInfo":{"count":1200}}""").Count);
        Assert.AreEqual(0, MempoolBlockParser.Parse("""{"action":"want","data":["blocks"]}""").Count);
        Assert.AreEqual(0, MempoolBlockParser.Parse("not json").Count);
    }
}
