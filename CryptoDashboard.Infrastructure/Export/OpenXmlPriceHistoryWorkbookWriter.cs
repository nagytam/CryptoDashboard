using System.Globalization;
using CryptoDashboard.Application.History;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace CryptoDashboard.Infrastructure.Export;

/// <summary>
/// Writes the price history as an Excel 2007+ workbook (.xlsx) with the Open XML SDK. The header row is bold and
/// frozen, the columns are filtered, and dates and numbers keep their Excel types so they can be sorted and summed.
/// </summary>
public sealed class OpenXmlPriceHistoryWorkbookWriter : IPriceHistoryWorkbookWriter
{
    // Indexes into cellXfs (see CreateStylesheet).
    private const uint HeaderStyle = 1;
    private const uint DateStyle = 2;
    private const uint PriceStyle = 3;
    private const uint PercentStyle = 4;
    private const uint VolumeStyle = 5;

    private const uint DateFormatId = 164;
    private const uint PriceFormatId = 165;

    private static readonly DateTime ExcelEpoch = new(1899, 12, 30, 0, 0, 0, DateTimeKind.Unspecified);

    public byte[] Write(string sheetName, IReadOnlyList<PriceHistoryRow> rows)
    {
        using var stream = new MemoryStream();
        using (var document = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = document.AddWorkbookPart();
            workbookPart.Workbook = new Workbook();

            var stylesPart = workbookPart.AddNewPart<WorkbookStylesPart>();
            stylesPart.Stylesheet = CreateStylesheet();

            var sheetPart = workbookPart.AddNewPart<WorksheetPart>();
            sheetPart.Worksheet = CreateWorksheet(rows);

            workbookPart.Workbook.Append(new Sheets(new Sheet
            {
                Id = workbookPart.GetIdOfPart(sheetPart),
                SheetId = 1U,
                Name = SafeSheetName(sheetName),
            }));
            workbookPart.Workbook.Save();
        }

        return stream.ToArray();
    }

    private static Worksheet CreateWorksheet(IReadOnlyList<PriceHistoryRow> rows)
    {
        var columns = PriceHistoryExport.Headers.Count;
        var sheetData = new SheetData();

        var header = new List<Cell>(columns);
        for (var column = 0; column < columns; column++)
        {
            header.Add(Text(Reference(column, 1), PriceHistoryExport.Headers[column], HeaderStyle));
        }
        sheetData.Append(new Row(header) { RowIndex = 1U });

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var number = (uint)(i + 2);
            var cells = new List<Cell>(columns)
            {
                Number(Reference(0, number), DateSerial(row.Date), DateStyle),
                Text(Reference(1, number), row.Coin),
                Text(Reference(2, number), row.Source),
                Number(Reference(3, number), (double)row.Open, PriceStyle),
                Number(Reference(4, number), (double)row.High, PriceStyle),
                Number(Reference(5, number), (double)row.Low, PriceStyle),
                Number(Reference(6, number), (double)row.Close, PriceStyle),
            };

            // The first candle has no change: keep its cell empty so the volume stays in its column.
            cells.Add(row.ChangePercent is { } change
                ? Number(Reference(7, number), (double)change, PercentStyle)
                : new Cell { CellReference = Reference(7, number), StyleIndex = PercentStyle });

            cells.Add(Number(Reference(8, number), (double)row.Volume, VolumeStyle));
            sheetData.Append(new Row(cells) { RowIndex = number });
        }

        var lastReference = Reference(columns - 1, (uint)(rows.Count + 1));

        return new Worksheet(
            new SheetViews(new SheetView(new Pane
                {
                    VerticalSplit = 1D,
                    TopLeftCell = "A2",
                    ActivePane = PaneValues.BottomLeft,
                    State = PaneStateValues.Frozen,
                })
                { WorkbookViewId = 0U }),
            new SheetFormatProperties { DefaultRowHeight = 15D },
            new Columns(
                ColumnWidth(1, 12), ColumnWidth(2, 8), ColumnWidth(3, 14), ColumnWidth(4, 14), ColumnWidth(5, 14),
                ColumnWidth(6, 14), ColumnWidth(7, 14), ColumnWidth(8, 12), ColumnWidth(9, 18)),
            sheetData,
            new AutoFilter { Reference = $"A1:{lastReference}" });
    }

    private static Stylesheet CreateStylesheet() =>
        new(
            new NumberingFormats(
                new NumberingFormat { NumberFormatId = DateFormatId, FormatCode = "yyyy-mm-dd" },
                new NumberingFormat { NumberFormatId = PriceFormatId, FormatCode = "#,##0.00########" }),
            new Fonts(
                new Font(new FontSize { Val = 11D }, new FontName { Val = "Calibri" }),
                new Font(new Bold(), new FontSize { Val = 11D }, new FontName { Val = "Calibri" })),
            new Fills(
                new Fill(new PatternFill { PatternType = PatternValues.None }),
                new Fill(new PatternFill { PatternType = PatternValues.Gray125 }),
                new Fill(new PatternFill(new ForegroundColor { Rgb = "FFE9EEF5" }) { PatternType = PatternValues.Solid })),
            new Borders(
                new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder())),
            new CellStyleFormats(new CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U }),
            new CellFormats(
                // 0: default
                new CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U },
                // 1: header, bold on a light fill
                new CellFormat { NumberFormatId = 0U, FontId = 1U, FillId = 2U, BorderId = 0U, FormatId = 0U, ApplyFont = true, ApplyFill = true },
                // 2: date
                new CellFormat { NumberFormatId = DateFormatId, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U, ApplyNumberFormat = true },
                // 3: price
                new CellFormat { NumberFormatId = PriceFormatId, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U, ApplyNumberFormat = true },
                // 4: percent, built-in "0.00"
                new CellFormat { NumberFormatId = 2U, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U, ApplyNumberFormat = true },
                // 5: volume, built-in "#,##0.00"
                new CellFormat { NumberFormatId = 4U, FontId = 0U, FillId = 0U, BorderId = 0U, FormatId = 0U, ApplyNumberFormat = true }),
            new CellStyles(new CellStyle { Name = "Normal", FormatId = 0U, BuiltinId = 0U }));

    private static Column ColumnWidth(uint index, double width) =>
        new() { Min = index, Max = index, Width = width, CustomWidth = true };

    private static Cell Text(string reference, string value, uint style = 0U) =>
        new(new InlineString(new Text(value)))
        {
            CellReference = reference,
            DataType = CellValues.InlineString,
            StyleIndex = style,
        };

    private static Cell Number(string reference, double value, uint style) =>
        new(new CellValue(value.ToString("R", CultureInfo.InvariantCulture)))
        {
            CellReference = reference,
            StyleIndex = style,
        };

    private static double DateSerial(DateOnly date) =>
        (date.ToDateTime(TimeOnly.MinValue) - ExcelEpoch).TotalDays;

    /// <summary>The A1-style reference of a zero-based column and a one-based row, such as "C7".</summary>
    private static string Reference(int column, uint row) => $"{(char)('A' + column)}{row}";

    /// <summary>Excel sheet names are at most 31 characters and cannot contain []:*?/\</summary>
    private static string SafeSheetName(string name)
    {
        var cleaned = new string(name.Select(c => "[]:*?/\\".Contains(c) ? ' ' : c).ToArray()).Trim();
        if (cleaned.Length == 0)
        {
            return "Price history";
        }

        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }
}
