using System.Globalization;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>The file formats the holdings can be exported to and imported from.</summary>
public enum PortfolioFormat
{
    Xml,
    Csv,
    Ofx,
    Qfx,
    Qif,
}

/// <summary>The file names, media types and readers of the portfolio formats.</summary>
public static class PortfolioFormats
{
    /// <summary>Every format, in the order the page offers them.</summary>
    public static readonly IReadOnlyList<PortfolioFormat> All =
        [PortfolioFormat.Xml, PortfolioFormat.Csv, PortfolioFormat.Ofx, PortfolioFormat.Qfx, PortfolioFormat.Qif];

    /// <summary>The format a file is in, from its name's extension (case ignored), or false when it is none of them.</summary>
    public static bool TryFromFileName(string fileName, out PortfolioFormat format)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        foreach (var candidate in All)
        {
            if (Extension(candidate) == extension)
            {
                format = candidate;
                return true;
            }
        }

        format = PortfolioFormat.Xml;
        return false;
    }

    /// <summary>The extension with its dot, for example ".ofx".</summary>
    public static string Extension(PortfolioFormat format) => format switch
    {
        PortfolioFormat.Csv => ".csv",
        PortfolioFormat.Ofx => ".ofx",
        PortfolioFormat.Qfx => ".qfx",
        PortfolioFormat.Qif => ".qif",
        _ => ".xml",
    };

    /// <summary>The media type of the file, for the browser's download.</summary>
    public static string MediaType(PortfolioFormat format) => format switch
    {
        PortfolioFormat.Csv => "text/csv",
        PortfolioFormat.Ofx or PortfolioFormat.Qfx => "application/x-ofx",
        PortfolioFormat.Qif => "text/plain",
        _ => "application/xml",
    };

    /// <summary>A file name such as "cryptodashboard-holdings-2026-12-07.ofx".</summary>
    public static string FileName(PortfolioFormat format, DateOnly day) =>
        $"cryptodashboard-holdings-{day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}{Extension(format)}";

    /// <summary>
    /// Reads the holdings of a file in the given format. OFX and QFX are read the same way. A CSV or XML file is read
    /// with its own rules; an OFX or QIF file may hold holdings the feed does not know, which are reported.
    /// </summary>
    public static HoldingsImport Import(PortfolioFormat format, string text, IReadOnlyDictionary<string, HoldingKind> knownSymbols) =>
        format switch
        {
            PortfolioFormat.Csv => HoldingsCsv.Parse(text, knownSymbols),
            PortfolioFormat.Ofx or PortfolioFormat.Qfx => HoldingsOfx.Import(text, knownSymbols),
            PortfolioFormat.Qif => HoldingsQif.Import(text, knownSymbols),
            _ => HoldingsXml.Import(text, knownSymbols),
        };
}
