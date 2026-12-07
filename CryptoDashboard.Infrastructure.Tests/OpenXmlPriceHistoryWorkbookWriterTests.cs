using System.Globalization;
using CryptoDashboard.Application.History;
using CryptoDashboard.Infrastructure.Export;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class OpenXmlPriceHistoryWorkbookWriterTests
{
    private static readonly IReadOnlyList<PriceHistoryRow> Rows =
    [
        new PriceHistoryRow(new DateOnly(2024, 1, 1), "BTC", "Yahoo Finance", 100.5m, 110m, 99m, 105m, null, 1234.5m),
        new PriceHistoryRow(new DateOnly(2024, 1, 2), "BTC", "Yahoo Finance", 105m, 111m, 104m, 110.25m, 4.7619m, 1000m),
    ];

    private static SpreadsheetDocument Open(byte[] bytes) =>
        SpreadsheetDocument.Open(new MemoryStream(bytes), isEditable: false);

    private static Cell CellAt(SpreadsheetDocument document, string reference) =>
        document.WorkbookPart!.WorksheetParts.Single().Worksheet!.Descendants<Cell>()
            .Single(cell => cell.CellReference == reference);

    [TestMethod]
    public void Write_CreatesOneSheetWithTheRequestedName()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("BTC daily prices", Rows));

        var sheet = document.WorkbookPart!.Workbook!.Sheets!.Elements<Sheet>().Single();
        Assert.AreEqual("BTC daily prices", sheet.Name!.Value);
    }

    [TestMethod]
    public void Write_HasTheHeaderRowAndOneRowPerCandle()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("BTC", Rows));

        var worksheet = document.WorkbookPart!.WorksheetParts.Single().Worksheet!;
        Assert.AreEqual(3, worksheet.Descendants<Row>().Count());
        Assert.AreEqual("Date", CellAt(document, "A1").InnerText);
        Assert.AreEqual("Volume (coins)", CellAt(document, "I1").InnerText);
        Assert.AreEqual("BTC", CellAt(document, "B2").InnerText);
        Assert.AreEqual("Yahoo Finance", CellAt(document, "C3").InnerText);
    }

    [TestMethod]
    public void Write_StoresDatesAndNumbersAsExcelValues()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("BTC", Rows));

        // Excel counts days from 1899-12-30, so 2024-01-01 is 45292.
        Assert.AreEqual("45292", CellAt(document, "A2").CellValue!.Text);
        Assert.AreEqual("105", CellAt(document, "G2").CellValue!.Text);
        Assert.AreEqual("4.7619", CellAt(document, "H3").CellValue!.Text);
        Assert.AreEqual("1000", CellAt(document, "I3").CellValue!.Text);
    }

    [TestMethod]
    public void Write_LeavesTheFirstChangeEmptyAndKeepsTheVolumeInItsColumn()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("BTC", Rows));

        Assert.IsNull(CellAt(document, "H2").CellValue);
        Assert.AreEqual(1234.5m, decimal.Parse(CellAt(document, "I2").CellValue!.Text, CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void Write_FreezesTheHeaderAndFiltersTheColumns()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("BTC", Rows));

        var worksheet = document.WorkbookPart!.WorksheetParts.Single().Worksheet!;
        Assert.AreEqual(PaneStateValues.Frozen, worksheet.Descendants<Pane>().Single().State!.Value);
        Assert.AreEqual("A1:I3", worksheet.Descendants<AutoFilter>().Single().Reference!.Value);
    }

    [TestMethod]
    public void Write_ReplacesCharactersExcelDoesNotAllowInSheetNames()
    {
        using var document = Open(new OpenXmlPriceHistoryWorkbookWriter().Write("A/B:C?", []));

        Assert.AreEqual("A B C", document.WorkbookPart!.Workbook!.Sheets!.Elements<Sheet>().Single().Name!.Value);
    }
}
