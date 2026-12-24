using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The holdings as an OFX investment statement (Open Financial Exchange, version 2.1.1 in XML form). Each holding is a
/// position of a security; a security is identified by its ticker, which is the application's symbol.
/// <para>
/// The format has no cost basis or purchase date in a position, so those are not written; OFX keeps the institute and the
/// account of each group of holdings in its account identifiers. A position needs a price, so a holding the feed has no
/// price for is written with a unit price of zero. A custom holding (one with no symbol) has no security in OFX and is
/// left out.
/// </para>
/// <para>
/// The reader accepts OFX 2.x XML and the older SGML form that Quicken writes in a .qfx file, with or without the header
/// lines, and reads the holdings of the investment statements.
/// </para>
/// </summary>
public static class HoldingsOfx
{
    /// <summary>Written for an institute or account that the holdings do not name, since OFX requires both.</summary>
    public const string Placeholder = "CryptoDashboard";

    private const string OfxDate = "yyyyMMddHHmmss";

    private static readonly Regex LeafLine = new(@"^\s*<([A-Za-z][A-Za-z0-9.]*)>([^<]+?)\s*$", RegexOptions.Compiled);
    private static readonly Regex BareAmpersand = new(@"&(?!(amp|lt|gt|quot|apos|#\d+|#x[0-9A-Fa-f]+);)", RegexOptions.Compiled);

    /// <summary>The OFX text of the priced holdings, with one investment statement for each institute and account.</summary>
    public static string Export(IEnumerable<HoldingLine> lines, DateTime asOf)
    {
        var priced = lines.Where(line => !line.Holding.IsCustom).ToList();
        var stamp = asOf.ToString(OfxDate, CultureInfo.InvariantCulture);

        var statements = new XElement("INVSTMTMSGSRSV1");
        var groups = priced.GroupBy(line => (Institute: line.Holding.Institute ?? "", Account: line.Holding.Account ?? ""));
        var trn = 0;
        foreach (var group in groups)
        {
            trn++;
            var positions = new XElement("INVPOSLIST");
            foreach (var line in group)
            {
                positions.Add(Position(line));
            }

            statements.Add(new XElement("INVSTMTTRNRS",
                new XElement("TRNUID", trn.ToString(CultureInfo.InvariantCulture)),
                Status(),
                new XElement("INVSTMTRS",
                    new XElement("DTASOF", stamp),
                    new XElement("CURDEF", "USD"),
                    new XElement("INVACCTFROM",
                        new XElement("BROKERID", group.Key.Institute.Length > 0 ? group.Key.Institute : Placeholder),
                        new XElement("ACCTID", group.Key.Account.Length > 0 ? group.Key.Account : Placeholder)),
                    positions)));
        }

        var securities = new XElement("SECLIST");
        foreach (var symbol in priced.Select(line => line.Holding).DistinctBy(holding => holding.Symbol))
        {
            securities.Add(Security(symbol));
        }

        var root = new XElement("OFX",
            new XElement("SIGNONMSGSRSV1",
                new XElement("SONRS",
                    Status(),
                    new XElement("DTSERVER", stamp),
                    new XElement("LANGUAGE", "ENG"))),
            statements,
            new XElement("SECLISTMSGSRSV1", securities));

        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
        var document = new XDocument(
            new XDeclaration("1.0", "UTF-8", null),
            new XProcessingInstruction("OFX", "OFXHEADER=\"200\" VERSION=\"211\" SECURITY=\"NONE\" OLDFILEUID=\"NONE\" NEWFILEUID=\"NONE\""),
            root);

        using var memory = new MemoryStream();
        using (var writer = XmlWriter.Create(memory, settings))
        {
            document.Save(writer);
        }

        return new UTF8Encoding(false).GetString(memory.ToArray());
    }

    /// <summary>
    /// Reads the holdings of the positions in OFX text. A security is matched to the application's symbols by its ticker,
    /// and the institute and account come from the statement the position is in. Rejected positions are reported with
    /// their position number; the file as a whole is refused when it is not OFX.
    /// </summary>
    public static HoldingsImport Import(string text, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
    {
        var start = text.IndexOf("<OFX", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return Failed(ImportProblem.NotThisFormat, "OFX");
        }

        XDocument document;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using var reader = XmlReader.Create(new StringReader(ToXml(text[start..])), settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            return Failed(ImportProblem.MalformedXml, ex.Message);
        }

        var root = document.Root;
        if (root is null || !root.Name.LocalName.Equals("OFX", StringComparison.OrdinalIgnoreCase))
        {
            return Failed(ImportProblem.NotThisFormat, "OFX");
        }

        // The ticker of each security, from the security list, by the security's unique id.
        var tickers = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var info in root.Descendants("SECINFO"))
        {
            var id = Value(info.Descendants("UNIQUEID").FirstOrDefault());
            if (id is { Length: > 0 })
            {
                tickers[id] = Value(info.Element("TICKER")) is { Length: > 0 } ticker ? ticker : id;
            }
        }

        var holdings = new List<Holding>();
        var issues = new List<ImportIssue>();
        var position = 0;
        foreach (var element in root.Descendants("INVPOS"))
        {
            position++;
            var id = Value(element.Element("SECID")?.Element("UNIQUEID"));
            if (id is null or { Length: 0 })
            {
                issues.Add(new ImportIssue(position, ImportProblem.MissingAttribute, "SECID"));
                continue;
            }

            var symbol = (tickers.TryGetValue(id, out var ticker) ? ticker : id).ToUpperInvariant();
            var account = element.Ancestors("INVSTMTRS").FirstOrDefault()?.Element("INVACCTFROM");
            var broker = Value(account?.Element("BROKERID"));
            var accountId = Value(account?.Element("ACCTID"));

            var result = HoldingReader.Read(new HoldingRecord(
                Symbol: symbol,
                Amount: Value(element.Element("UNITS")),
                Institute: broker is null or Placeholder ? null : broker,
                Account: accountId is null or Placeholder ? null : accountId), knownSymbols);

            if (result.Problem is { } problem)
            {
                issues.Add(new ImportIssue(position, problem, result.Detail));
            }
            else
            {
                holdings.Add(result.Holding!);
            }
        }

        return new HoldingsImport(holdings, issues);
    }

    private static XElement Position(HoldingLine line)
    {
        var holding = line.Holding;
        var unitPrice = line.Price?.Price ?? 0m;
        var value = holding.Amount * unitPrice;
        var inner = new XElement("INVPOS",
            new XElement("SECID",
                new XElement("UNIQUEID", holding.Symbol),
                new XElement("UNIQUEIDTYPE", "TICKER")),
            new XElement("HELDINACCT", "CASH"),
            new XElement("POSTYPE", "LONG"),
            new XElement("UNITS", Number(holding.Amount)),
            new XElement("UNITPRICE", Number(unitPrice)),
            new XElement("MKTVAL", Number(value)),
            new XElement("DTPRICEASOF", line.Price?.Date is { } date
                ? date.ToDateTime(TimeOnly.MinValue).ToString(OfxDate, CultureInfo.InvariantCulture)
                : DateTime.UnixEpoch.ToString(OfxDate, CultureInfo.InvariantCulture)),
            new XElement("CURRENCY",
                new XElement("CURRATE", "1"),
                new XElement("CURSYM", "USD")));

        return new XElement(holding.Kind switch
        {
            HoldingKind.Stock => "POSSTOCK",
            HoldingKind.Fund => "POSMF",
            _ => "POSOTHER",
        }, inner);
    }

    private static XElement Security(Holding holding)
    {
        var info = new XElement("SECINFO",
            new XElement("SECID",
                new XElement("UNIQUEID", holding.Symbol),
                new XElement("UNIQUEIDTYPE", "TICKER")),
            new XElement("SECNAME", holding.Symbol),
            new XElement("TICKER", holding.Symbol));

        return new XElement(holding.Kind switch
        {
            HoldingKind.Stock => "STOCKINFO",
            HoldingKind.Fund => "MFINFO",
            _ => "OTHERINFO",
        }, info);
    }

    private static XElement Status() =>
        new("STATUS", new XElement("CODE", "0"), new XElement("SEVERITY", "INFO"));

    /// <summary>
    /// Turns the older SGML form into XML: a line "&lt;TAG&gt;value" with no closing tag gets one, and a bare "&amp;" in a
    /// value is escaped. Text that is already XML passes through unchanged.
    /// </summary>
    private static string ToXml(string text)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var match = LeafLine.Match(lines[i]);
            if (match.Success)
            {
                var value = BareAmpersand.Replace(match.Groups[2].Value, "&amp;");
                lines[i] = $"<{match.Groups[1].Value}>{value}</{match.Groups[1].Value}>";
            }
        }

        return string.Join('\n', lines);
    }

    private static string? Value(XElement? element) =>
        element?.Value.Trim() is { Length: > 0 } text ? text : null;

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static HoldingsImport Failed(ImportProblem problem, string detail) =>
        new([], [new ImportIssue(0, problem, detail)]);
}
