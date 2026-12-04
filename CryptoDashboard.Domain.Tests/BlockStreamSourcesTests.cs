using CryptoDashboard.Domain.Network;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BlockStreamSourcesTests
{
    [TestMethod]
    public void MempoolSpace_IsALiveBlockSourceNotAPriceSource()
    {
        Assert.AreEqual("mempool.space", BlockStreamSources.MempoolSpace.Name);
        Assert.AreEqual(DataSourceKind.LiveBlocks, BlockStreamSources.MempoolSpace.Kind);
    }

    [TestMethod]
    public void TheLiveBlockSourceIsListedAmongTheDataSources()
    {
        CollectionAssert.AreEqual(new[] { "mempool.space" }, DataSources.Of(DataSourceKind.LiveBlocks).Select(source => source.Name).ToArray());
    }

    [TestMethod]
    public void TheLiveBlockSourceIsNotOfferedAsAPriceRealtimeSource()
    {
        var realtime = DataSources.Of(DataSourceKind.Realtime).Select(source => source.Name).ToArray();

        CollectionAssert.DoesNotContain(realtime, "mempool.space");
        CollectionAssert.AreEqual(new[] { "Binance", "Coinbase", "Kraken" }, realtime);
    }
}
