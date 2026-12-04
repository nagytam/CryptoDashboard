using CryptoDashboard.Domain.Holders;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class LargestHolderTests
{
    private const string XrpJson = """
        [{"account":"rDdXiA3M4mYTQ4cFpWkVXfc2UaAXCFWeCK","balance":215496013,"supply":5000000215496013,
          "name":{"name":"Ripple","desc":"12","verified":true}},
         {"account":"rKwJaGmB5Hz24Qs2iyCaTdUuL1WsEXUWy5","balance":202617863,"name":null}]
        """;

    private const string EthJson = """
        {"items":[{"hash":"0x00000000219ab540356cBB839Cbe05303d7705Fa","coin_balance":"94195520745713830326075607",
          "is_contract":true,"ens_domain_name":null,
          "metadata":{"tags":[{"name":"Eth 2.0 Deposit Contract"}]}},
         {"hash":"0x28140cb1ac771d4add91ee23788e50249c10263d","coin_balance":"1","is_contract":false,"ens_domain_name":null}],
         "next_page_params":null}
        """;

    [TestMethod]
    public void XrpScan_TheFirstAccountIsTheLargest_InWholeXrp()
    {
        var top = XrpScanHolderSource.ParseTop(XrpJson);

        Assert.AreEqual("rDdXiA3M4mYTQ4cFpWkVXfc2UaAXCFWeCK", top.Address);
        Assert.AreEqual(215496013m, top.Balance);
        Assert.AreEqual("Ripple", top.Label);
        Assert.IsFalse(top.IsContract);
    }

    [TestMethod]
    public void XrpScan_AnAccountWithoutAName_HasNoLabel()
    {
        var top = XrpScanHolderSource.ParseTop("[{\"account\":\"rX\",\"balance\":5,\"name\":null}]");

        Assert.IsNull(top.Label);
    }

    [TestMethod]
    public void XrpScan_AnEmptyList_IsAFormatError()
    {
        Assert.ThrowsExactly<FormatException>(() => XrpScanHolderSource.ParseTop("[]"));
    }

    [TestMethod]
    public void Blockscout_TheBalanceIsConvertedFromWeiToEth()
    {
        var top = BlockscoutHolderSource.ParseTop(EthJson);

        Assert.AreEqual("0x00000000219ab540356cBB839Cbe05303d7705Fa", top.Address);
        Assert.AreEqual(94195520.745713830326075607m, top.Balance);
        Assert.IsTrue(top.IsContract);
        Assert.AreEqual("Eth 2.0 Deposit Contract", top.Label);
    }

    [TestMethod]
    public void Blockscout_ENSNameIsPreferredOverTheTag()
    {
        var json = """{"items":[{"hash":"0xabc","coin_balance":"1000000000000000000","is_contract":false,"ens_domain_name":"vitalik.eth","metadata":{"tags":[{"name":"Other"}]}}]}""";

        var top = BlockscoutHolderSource.ParseTop(json);

        Assert.AreEqual("vitalik.eth", top.Label);
        Assert.AreEqual(1m, top.Balance);
    }

    [TestMethod]
    public void Blockscout_NoAddresses_IsAFormatError()
    {
        Assert.ThrowsExactly<FormatException>(() => BlockscoutHolderSource.ParseTop("{\"items\":[]}"));
    }

    [TestMethod]
    public void Lines_WriteTheHeaderThenOneRowPerCoin_WithoutSeparatorsInTheLabel()
    {
        var rows = new[]
        {
            new LargestHolder("XRP", "XRPScan", "rX", 215496013m, "Ripple; Treasury", false, new DateOnly(2026, 12, 4)),
            new LargestHolder("ETH", "Blockscout", "0xabc", 1.5m, null, true, new DateOnly(2026, 12, 4)),
        };

        var lines = LargestHolderFile.Lines(rows);

        Assert.AreEqual(LargestHolderFile.Header, lines[0]);
        Assert.AreEqual("XRP;XRPScan;rX;215496013;Ripple  Treasury;false;2026-12-04", lines[1]);
        Assert.AreEqual("ETH;Blockscout;0xabc;1.5;;true;2026-12-04", lines[2]);
    }

    [TestMethod]
    public async Task Updater_AFailedSource_KeepsTheRowStoredBefore()
    {
        var directory = Path.Combine(Path.GetTempPath(), "largest-holder-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, LargestHolderFile.FileName);
        Directory.CreateDirectory(directory);
        try
        {
            var day = new DateOnly(2026, 12, 3);
            await GzipFile.WriteLinesAsync(path, LargestHolderFile.Lines(
            [
                new LargestHolder("XRP", "XRPScan", "rOld", 1m, "Old", false, day),
                new LargestHolder("ETH", "Blockscout", "0xOld", 2m, null, false, day),
            ]));

            var updater = new LargestHolderUpdater(path,
            [
                new FakeSource("XRP", "XRPScan", () => Task.FromResult(new TopHolder("rNew", 3m, "New", false))),
                new FakeSource("ETH", "Blockscout", () => Task.FromException<TopHolder>(new HttpRequestException("down"))),
            ]);

            var (changed, failures) = await updater.UpdateAsync(new DateOnly(2026, 12, 4));

            Assert.IsTrue(changed);
            Assert.AreEqual(1, failures);
            var rows = LargestHolderFile.Read(path);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("rNew", rows[0].Address);
            Assert.AreEqual(new DateOnly(2026, 12, 4), rows[0].AsOf);
            Assert.AreEqual("0xOld", rows[1].Address);
            Assert.AreEqual(day, rows[1].AsOf);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [TestMethod]
    public async Task Updater_TheSameAnswerTheSameDay_WritesNothing()
    {
        var directory = Path.Combine(Path.GetTempPath(), "largest-holder-" + Guid.NewGuid().ToString("N"));
        var path = Path.Combine(directory, LargestHolderFile.FileName);
        Directory.CreateDirectory(directory);
        try
        {
            var updater = new LargestHolderUpdater(path,
            [
                new FakeSource("XRP", "XRPScan", () => Task.FromResult(new TopHolder("rA", 3m, null, false))),
            ]);
            var today = new DateOnly(2026, 12, 4);

            Assert.IsTrue((await updater.UpdateAsync(today)).Changed);
            Assert.IsFalse((await updater.UpdateAsync(today)).Changed);
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private sealed class FakeSource(string symbol, string sourceName, Func<Task<TopHolder>> fetch) : IHolderSource
    {
        public string Symbol => symbol;

        public string SourceName => sourceName;

        public Task<TopHolder> FetchTopAsync() => fetch();
    }
}
