using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class HoldingsXmlTests
{
    private static readonly IReadOnlyDictionary<string, HoldingKind> Known = new Dictionary<string, HoldingKind>(StringComparer.Ordinal)
    {
        ["BTCUSDT"] = HoldingKind.Coin,
        ["ETHUSDT"] = HoldingKind.Coin,
        ["NESN.SW"] = HoldingKind.Stock,
    };

    [TestMethod]
    public void ExportThenImport_KeepsEveryField()
    {
        var holdings = new[]
        {
            new Holding(Guid.NewGuid(), "BTCUSDT", 0.25m, new DateOnly(2024, 1, 15), 42000.5m, "Cold storage, \"main\" & <spare>"),
            new Holding(Guid.NewGuid(), "ETHUSDT", 3m, null, null, null),
        };

        var xml = HoldingsXml.Export(holdings);
        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(2, result.Holdings.Count);
        var first = result.Holdings[0];
        Assert.AreEqual("BTCUSDT", first.Symbol);
        Assert.AreEqual(0.25m, first.Amount);
        Assert.AreEqual(new DateOnly(2024, 1, 15), first.PurchaseDate);
        Assert.AreEqual(42000.5m, first.CostPrice);
        Assert.AreEqual("Cold storage, \"main\" & <spare>", first.Note);
        Assert.IsNull(result.Holdings[1].PurchaseDate);
        Assert.IsNull(result.Holdings[1].CostPrice);
        Assert.IsNull(result.Holdings[1].Note);
    }

    [TestMethod]
    public void ExportThenImport_KeepsTheInstituteAndAccount()
    {
        var holdings = new[]
        {
            new Holding(Guid.NewGuid(), "BTCUSDT", 1m, null, null, null, "Example Bank", "Savings & \"ISA\""),
            new Holding(Guid.NewGuid(), "ETHUSDT", 2m, null, null, null),
        };

        var result = HoldingsXml.Import(HoldingsXml.Export(holdings), Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual("Example Bank", result.Holdings[0].Institute);
        Assert.AreEqual("Savings & \"ISA\"", result.Holdings[0].Account);
        Assert.IsNull(result.Holdings[1].Institute);
        Assert.IsNull(result.Holdings[1].Account);
    }

    [TestMethod]
    public void Import_RejectsAnInstituteThatIsTooLong()
    {
        var xml = "<holdings version=\"1\"><holding symbol=\"BTCUSDT\" amount=\"1\" institute=\""
            + new string('x', HoldingRules.MaxLabelLength + 1) + "\"/></holdings>";

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.InstituteTooLong, result.Issues[0].Problem);
    }

    [TestMethod]
    public void Export_WritesAnXmlDeclarationAndTheInvariantDecimalPoint()
    {
        var xml = HoldingsXml.Export([new Holding(Guid.NewGuid(), "BTCUSDT", 1.5m, null, 1234.5m, null)]);

        StringAssert.StartsWith(xml, "<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        StringAssert.Contains(xml, "amount=\"1.5\"");
        StringAssert.Contains(xml, "costPrice=\"1234.5\"");
    }

    [TestMethod]
    public void Import_AcceptsNumbersWithADotWhateverTheCulture()
    {
        var xml = "<holdings><holding symbol=\"BTCUSDT\" amount=\"0.5\" purchasePrice=\"30000.75\"/></holdings>";

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0.5m, result.Holdings[0].Amount);
        Assert.AreEqual(30000.75m, result.Holdings[0].CostPrice);
        Assert.AreEqual("USD", result.Holdings[0].Currency, "a purchasePrice is in US dollars");
    }

    [TestMethod]
    public void ExportThenImport_KeepsTheCostCurrencyIsinAndStockExchange()
    {
        var holdings = new[]
        {
            new Holding(Guid.NewGuid(), "NESN.SW", 10m, null, 90m, null, Kind: HoldingKind.Stock, Currency: "CHF", Isin: "CH0038863350", StockExchange: "SIX Swiss Exchange"),
        };

        var result = HoldingsXml.Import(HoldingsXml.Export(holdings), Known);

        var imported = result.Holdings[0];
        Assert.AreEqual(90m, imported.CostPrice);
        Assert.AreEqual("CHF", imported.Currency);
        Assert.AreEqual("CH0038863350", imported.Isin);
        Assert.AreEqual("SIX Swiss Exchange", imported.StockExchange);
    }

    [TestMethod]
    public void Import_RejectsAnIsinWithAWrongCheckDigit()
    {
        var xml = "<holdings><holding symbol=\"NESN.SW\" amount=\"1\" isin=\"US0378331006\"/></holdings>";

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.IsinInvalid, result.Issues[0].Problem);
    }

    [TestMethod]
    public void ExportThenImport_KeepsTheCurrencyOfACustomHoldingsManualPrice()
    {
        var holdings = new[]
        {
            new Holding(Guid.NewGuid(), "", 40m, null, null, null, Name: "Index fund", ManualPrice: 131.2m, Kind: HoldingKind.Fund, Currency: "CHF"),
        };

        var imported = HoldingsXml.Import(HoldingsXml.Export(holdings), Known).Holdings[0];

        Assert.AreEqual(131.2m, imported.ManualPrice);
        Assert.AreEqual("CHF", imported.Currency);
    }

    [TestMethod]
    public void Import_ReadsAnOmittedCurrencyAsUsDollars()
    {
        var xml = "<holdings><holding symbol=\"BTCUSDT\" amount=\"1\" costPrice=\"40000\"/></holdings>";

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual("USD", result.Holdings[0].Currency);
        Assert.AreEqual(40000m, result.Holdings[0].CostPrice);
    }

    [TestMethod]
    public void Import_KeepsTheValidHoldingsAndReportsEachRejectedOne()
    {
        var xml = """
            <holdings>
              <holding symbol="BTCUSDT" amount="1"/>
              <holding symbol="DOGEUSDT" amount="100"/>
              <holding symbol="ETHUSDT" amount="abc"/>
              <holding symbol="ETHUSDT" amount="0"/>
              <holding symbol="ETHUSDT" amount="2" purchaseDate="15/01/2024"/>
              <holding amount="2"/>
              <holding symbol="ETHUSDT" amount="2" purchasePrice="-5"/>
            </holdings>
            """;

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(1, result.Holdings.Count);
        CollectionAssert.AreEqual(
            new[]
            {
                (2, ImportProblem.UnknownSymbol),
                (3, ImportProblem.InvalidNumber),
                (4, ImportProblem.AmountNotPositive),
                (5, ImportProblem.InvalidDate),
                (6, ImportProblem.MissingAttribute),
                (7, ImportProblem.CostPriceNegative),
            },
            result.Issues.Select(issue => (issue.Position, issue.Problem)).ToArray());
    }

    [TestMethod]
    public void Import_RejectsADocumentTypeDeclaration_SoNoExternalContentIsLoaded()
    {
        var xml = """
            <?xml version="1.0"?>
            <!DOCTYPE holdings [ <!ENTITY secret SYSTEM "file:///etc/passwd"> ]>
            <holdings><holding symbol="BTCUSDT" amount="&secret;"/></holdings>
            """;

        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.MalformedXml, result.Issues.Single().Problem);
    }

    [TestMethod]
    public void Import_MalformedXml_ReportsTheFileAsAWhole()
    {
        var result = HoldingsXml.Import("<holdings><holding", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.MalformedXml, result.Issues.Single().Problem);
        Assert.AreEqual(0, result.Issues.Single().Position);
    }

    [TestMethod]
    public void Import_WrongRoot_IsRefused()
    {
        var result = HoldingsXml.Import("<portfolio><holding symbol=\"BTCUSDT\" amount=\"1\"/></portfolio>", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.WrongRoot, result.Issues.Single().Problem);
    }

    [TestMethod]
    public void Import_UnknownElementsAreSkippedAndReported()
    {
        var result = HoldingsXml.Import("<holdings><other/><holding symbol=\"BTCUSDT\" amount=\"1\"/></holdings>", Known);

        Assert.AreEqual(1, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.UnknownElement, result.Issues.Single().Problem);
        Assert.AreEqual("other", result.Issues.Single().Detail);
    }

    [TestMethod]
    public void ExportThenImport_KeepsAStockAndACustomHolding()
    {
        var holdings = new[]
        {
            new Holding(Guid.NewGuid(), "NESN.SW", 10m, new DateOnly(2025, 3, 1), 90m, null, Kind: HoldingKind.Stock),
            new Holding(Guid.NewGuid(), "", 40m, null, null, "Fund note", Kind: HoldingKind.Fund, Name: "Example Index Fund", ManualPrice: 131.2m),
        };

        var xml = HoldingsXml.Export(holdings);
        var result = HoldingsXml.Import(xml, Known);

        Assert.AreEqual(0, result.Issues.Count);
        var stock = result.Holdings[0];
        Assert.AreEqual(HoldingKind.Stock, stock.Kind);
        Assert.AreEqual("NESN.SW", stock.Symbol);
        Assert.IsFalse(stock.IsCustom);
        var custom = result.Holdings[1];
        Assert.AreEqual(HoldingKind.Fund, custom.Kind);
        Assert.IsTrue(custom.IsCustom);
        Assert.AreEqual("Example Index Fund", custom.Name);
        Assert.AreEqual(131.2m, custom.ManualPrice);
        Assert.AreEqual(40m, custom.Amount);
        Assert.IsFalse(xml.Contains("symbol=\"\"", StringComparison.Ordinal), "a custom holding has no symbol attribute");
    }

    [TestMethod]
    public void Import_WithoutAKind_ReadsAKnownSymbolWithItsFeedKind()
    {
        var result = HoldingsXml.Import("<holdings><holding symbol=\"NESN.SW\" amount=\"2\"/></holdings>", Known);

        Assert.AreEqual(0, result.Issues.Count);
        Assert.AreEqual(HoldingKind.Stock, result.Holdings.Single().Kind);
    }

    [TestMethod]
    public void Import_AStatedKindThatDisagreesWithTheFeed_IsRefused()
    {
        var result = HoldingsXml.Import("<holdings><holding kind=\"coin\" symbol=\"NESN.SW\" amount=\"2\"/></holdings>", Known);

        Assert.AreEqual(0, result.Holdings.Count);
        Assert.AreEqual(ImportProblem.UnknownSymbol, result.Issues.Single().Problem);
    }

    [TestMethod]
    public void Import_CustomHoldings_NeedANameAndAManualPrice()
    {
        var xml = """
            <holdings>
              <holding kind="stock" amount="1" manualPrice="5"/>
              <holding kind="stock" name="Acme" amount="1"/>
              <holding kind="stock" name="Acme" amount="1" manualPrice="-1"/>
              <holding kind="coin" name="Acme" amount="1" manualPrice="5"/>
              <holding kind="bond" name="Acme" amount="1" manualPrice="5"/>
              <holding kind="fund" name="Index" amount="1" manualPrice="0"/>
            </holdings>
            """;

        var result = HoldingsXml.Import(xml, Known);

        CollectionAssert.AreEqual(
            new[]
            {
                (1, ImportProblem.MissingAttribute),
                (2, ImportProblem.MissingAttribute),
                (3, ImportProblem.ManualPriceNegative),
                (4, ImportProblem.MissingAttribute),
                (5, ImportProblem.UnknownKind),
            },
            result.Issues.Select(issue => (issue.Position, issue.Problem)).ToArray());
        Assert.AreEqual(0m, result.Holdings.Single().ManualPrice, "a fund worth nothing is valid");
    }
}
