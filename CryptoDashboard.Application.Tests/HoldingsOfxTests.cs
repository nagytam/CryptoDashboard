using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsOfxTests
{
    private static readonly IReadOnlyDictionary<string, HoldingKind> Known = new Dictionary<string, HoldingKind>(StringComparer.Ordinal)
    {
        ["BTCUSDT"] = HoldingKind.Coin,
        ["NESN.SW"] = HoldingKind.Stock,
    };

    // The older SGML form that Quicken writes: header lines, and leaf elements without a closing tag.
    private const string QuickenSgml = """
        OFXHEADER:100
        DATA:OFXSGML
        VERSION:102
        SECURITY:NONE
        ENCODING:USASCII
        CHARSET:1252
        COMPRESSION:NONE
        OLDFILEUID:NONE
        NEWFILEUID:NONE

        <OFX>
        <SIGNONMSGSRSV1>
        <SONRS>
        <STATUS>
        <CODE>0
        <SEVERITY>INFO
        </STATUS>
        <DTSERVER>20261224
        <LANGUAGE>ENG
        </SONRS>
        </SIGNONMSGSRSV1>
        <INVSTMTMSGSRSV1>
        <INVSTMTTRNRS>
        <TRNUID>1
        <STATUS>
        <CODE>0
        <SEVERITY>INFO
        </STATUS>
        <INVSTMTRS>
        <DTASOF>20261224
        <CURDEF>USD
        <INVACCTFROM>
        <BROKERID>Example Bank
        <ACCTID>Savings
        </INVACCTFROM>
        <INVPOSLIST>
        <POSSTOCK>
        <INVPOS>
        <SECID>
        <UNIQUEID>NESN.SW
        <UNIQUEIDTYPE>TICKER
        </SECID>
        <UNITS>10
        <UNITPRICE>90
        <MKTVAL>900
        </INVPOS>
        </POSSTOCK>
        </INVPOSLIST>
        </INVSTMTRS>
        </INVSTMTTRNRS>
        </INVSTMTMSGSRSV1>
        <SECLISTMSGSRSV1>
        <SECLIST>
        <STOCKINFO>
        <SECINFO>
        <SECID>
        <UNIQUEID>NESN.SW
        <UNIQUEIDTYPE>TICKER
        </SECID>
        <SECNAME>Nestle & Co
        <TICKER>NESN.SW
        </SECINFO>
        </STOCKINFO>
        </SECLIST>
        </SECLISTMSGSRSV1>
        </OFX>
        """;

    private static HoldingLine Line(Holding holding, decimal price) =>
        new(holding, HoldingStatus.Priced, new HoldingPrice(price, null, IsLive: true), null, null, null);

    [TestMethod]
    public void ExportThenImport_KeepsTheSymbolsAmountsAndAccounts()
    {
        var lines = new[]
        {
            Line(new Holding(Guid.NewGuid(), "BTCUSDT", 0.5m, null, null, null, "Example Bank", "Savings"), 40000m),
            Line(new Holding(Guid.NewGuid(), "NESN.SW", 10m, null, null, null), 90m),
        };

        var result = HoldingsOfx.Import(HoldingsOfx.Export(lines, new DateTime(2026, 12, 24, 12, 0, 0)), Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(2, result.Holdings.Count);
        var coin = result.Holdings.Single(holding => holding.Symbol == "BTCUSDT");
        Assert.AreEqual(0.5m, coin.Amount);
        Assert.AreEqual("Example Bank", coin.Institute);
        Assert.AreEqual("Savings", coin.Account);
        var stock = result.Holdings.Single(holding => holding.Symbol == "NESN.SW");
        Assert.AreEqual(HoldingKind.Stock, stock.Kind);
        Assert.AreEqual(10m, stock.Amount);
        Assert.IsNull(stock.Institute);
        Assert.IsNull(stock.Account);
    }

    [TestMethod]
    public void Export_LeavesOutCustomHoldings()
    {
        var custom = new Holding(Guid.NewGuid(), "", 40m, null, null, null, Kind: HoldingKind.Fund, Name: "Example Index Fund", ManualPrice: 131.2m);

        var text = HoldingsOfx.Export([new HoldingLine(custom, HoldingStatus.NoPrice, null, null, null, null)], DateTime.UtcNow);

        Assert.IsFalse(text.Contains("Example Index Fund", StringComparison.Ordinal));
    }

    [TestMethod]
    public void Import_ReadsTheSgmlFormOfQuicken()
    {
        var result = HoldingsOfx.Import(QuickenSgml, Known);

        Assert.AreEqual(0, result.Issues.Count);
        var holding = result.Holdings.Single();
        Assert.AreEqual("NESN.SW", holding.Symbol);
        Assert.AreEqual(10m, holding.Amount);
        Assert.AreEqual("Example Bank", holding.Institute);
        Assert.AreEqual("Savings", holding.Account);
    }

    [TestMethod]
    public void Import_ReportsASecurityThatIsNotKnown()
    {
        var text = QuickenSgml.Replace("NESN.SW", "XYZ.SW", StringComparison.Ordinal);

        var result = HoldingsOfx.Import(text, Known);

        Assert.AreEqual(0, result.Holdings.Count);
        var issue = result.Issues.Single();
        Assert.AreEqual(1, issue.Position);
        Assert.AreEqual(ImportProblem.UnknownSymbol, issue.Problem);
        Assert.AreEqual("XYZ.SW", issue.Detail);
    }

    [TestMethod]
    public void Import_RefusesAFileThatIsNotOfx()
    {
        var result = HoldingsOfx.Import("<holdings version=\"1\"/>", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.NotThisFormat, result.Issues.Single().Problem);
    }
}
