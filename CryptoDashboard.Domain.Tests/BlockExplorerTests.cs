using CryptoDashboard.Domain.Explorers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class BlockExplorerTests
{
    [TestMethod]
    public void Explorers_OneForEachOfBitcoinEthereumAndRipple()
    {
        CollectionAssert.AreEqual(
            new[] { "BTC", "ETH", "XRP" },
            BlockExplorers.All.Select(explorer => explorer.Coin).ToArray());
    }

    [TestMethod]
    public void ForCoin_FindsTheExplorerOfTheTickerWithoutCase()
    {
        Assert.AreEqual("mempool.space", BlockExplorers.ForCoin("BTC")?.Name);
        Assert.AreEqual("Blockscout", BlockExplorers.ForCoin("eth")?.Name);
        Assert.AreEqual("XRPScan", BlockExplorers.ForCoin("XRP")?.Name);
    }

    [TestMethod]
    public void ForCoin_ACoinWithoutAnExplorer_IsNull()
    {
        Assert.IsNull(BlockExplorers.ForCoin("DOGE"));
    }

    [TestMethod]
    public void Urls_FillTheAddressTransactionAndBlockIntoTheExplorerPages()
    {
        Assert.AreEqual("https://mempool.space/address/bc1q", BlockExplorers.AddressUrl(BlockExplorers.Bitcoin, "bc1q"));
        Assert.AreEqual("https://eth.blockscout.com/tx/0xT", BlockExplorers.TransactionUrl(BlockExplorers.Ethereum, "0xT"));
        Assert.AreEqual("https://xrpscan.com/ledger/100", BlockExplorers.BlockUrl(BlockExplorers.Ripple, "100"));
    }

    [TestMethod]
    public void Urls_EveryExplorerHasItsHomePageAndFormats()
    {
        foreach (var explorer in BlockExplorers.All)
        {
            Assert.IsTrue(explorer.Url.StartsWith("https://", StringComparison.Ordinal), explorer.Coin);
            Assert.IsTrue(explorer.AddressUrlFormat.Contains("{0}", StringComparison.Ordinal), explorer.Coin);
            Assert.IsTrue(explorer.TransactionUrlFormat.Contains("{0}", StringComparison.Ordinal), explorer.Coin);
            Assert.IsTrue(explorer.BlockUrlFormat.Contains("{0}", StringComparison.Ordinal), explorer.Coin);
        }
    }
}
