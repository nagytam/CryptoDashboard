namespace CryptoDashboard.Application.History;

/// <summary>Port: writes price history rows as an Excel workbook (.xlsx). The infrastructure layer decides the file format library.</summary>
public interface IPriceHistoryWorkbookWriter
{
    /// <summary>Returns the workbook bytes: one sheet with the <see cref="PriceHistoryExport.Headers"/> row and one row per candle.</summary>
    byte[] Write(string sheetName, IReadOnlyList<PriceHistoryRow> rows);
}
