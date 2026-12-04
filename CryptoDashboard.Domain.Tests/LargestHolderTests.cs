using CryptoDashboard.Domain.Holders;
using CryptoDashboard.Domain.Prices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class LargestHolderTests
{
    [TestMethod]
    public void LargestHolderDataSources_AreXrpScanAndBlockscout()
    {
        CollectionAssert.AreEqual(
            new[] { "XRPScan", "Blockscout" },
            DataSources.Of(DataSourceKind.LargestHolders).Select(source => source.Name).ToArray());
    }

    [TestMethod]
    public void AddressUrl_LinksToTheAddressPageOfTheNamedSource()
    {
        Assert.AreEqual("https://xrpscan.com/account/rA", LargestHolderSources.AddressUrl("XRPScan", "rA"));
        Assert.AreEqual("https://eth.blockscout.com/address/0xB", LargestHolderSources.AddressUrl("Blockscout", "0xB"));
    }

    [TestMethod]
    public void AddressUrl_AnUnknownSource_IsNull()
    {
        Assert.IsNull(LargestHolderSources.AddressUrl("Nowhere", "rA"));
    }
}
