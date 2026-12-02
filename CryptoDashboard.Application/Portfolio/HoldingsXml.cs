using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The XML file that carries the holdings in and out of the browser. Each holding is one element:
/// <code>
/// &lt;holdings version="1"&gt;
///   &lt;holding symbol="BTCUSDT" amount="0.5" purchaseDate="2026-01-15" purchasePrice="42000.5" note="Cold storage" institute="Example Bank" account="Savings"/&gt;
/// &lt;/holdings&gt;
/// </code>
/// Numbers use the invariant culture (a dot as the decimal separator) and dates are yyyy-MM-dd. Only
/// <c>symbol</c> and <c>amount</c> are required; <c>institute</c> and <c>account</c> are optional.
/// </summary>
public static class HoldingsXml
{
    public const string RootName = "holdings";
    public const string HoldingName = "holding";
    public const string Version = "1";

    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>The XML text of the holdings, with a UTF-8 declaration.</summary>
    public static string Export(IEnumerable<Holding> holdings)
    {
        var root = new XElement(RootName, new XAttribute("version", Version));
        foreach (var holding in holdings)
        {
            var element = new XElement(HoldingName,
                new XAttribute("symbol", holding.Symbol),
                new XAttribute("amount", holding.Amount.ToString(CultureInfo.InvariantCulture)));

            if (holding.PurchaseDate is { } date)
            {
                element.Add(new XAttribute("purchaseDate", date.ToString(DateFormat, CultureInfo.InvariantCulture)));
            }

            if (holding.PurchasePrice is { } price)
            {
                element.Add(new XAttribute("purchasePrice", price.ToString(CultureInfo.InvariantCulture)));
            }

            if (!string.IsNullOrEmpty(holding.Note))
            {
                element.Add(new XAttribute("note", holding.Note));
            }

            if (!string.IsNullOrEmpty(holding.Institute))
            {
                element.Add(new XAttribute("institute", holding.Institute));
            }

            if (!string.IsNullOrEmpty(holding.Account))
            {
                element.Add(new XAttribute("account", holding.Account));
            }

            root.Add(element);
        }

        // The bytes are written as UTF-8, so the declaration says utf-8 (a StringWriter would say utf-16).
        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) };
        using var memory = new MemoryStream();
        using (var writer = XmlWriter.Create(memory, settings))
        {
            new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(writer);
        }

        return new UTF8Encoding(false).GetString(memory.ToArray());
    }

    /// <summary>
    /// Reads holdings from XML text. Valid holdings are returned even when others are rejected, and every rejected
    /// one is reported with its position (1 for the first holding element). Symbols must be in
    /// <paramref name="knownSymbols"/>. DTDs are refused, so the file cannot pull in external content.
    /// </summary>
    public static HoldingsImport Import(string xml, IReadOnlySet<string> knownSymbols)
    {
        XDocument document;
        try
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
            };
            using var reader = XmlReader.Create(new StringReader(xml), settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            return Failed(ImportProblem.MalformedXml, ex.Message);
        }

        var root = document.Root;
        if (root is null || root.Name.LocalName != RootName || root.Name.NamespaceName.Length > 0)
        {
            return Failed(ImportProblem.WrongRoot, root?.Name.LocalName ?? "");
        }

        var holdings = new List<Holding>();
        var issues = new List<ImportIssue>();
        var position = 0;
        foreach (var element in root.Elements())
        {
            if (element.Name.LocalName != HoldingName || element.Name.NamespaceName.Length > 0)
            {
                issues.Add(new ImportIssue(position, ImportProblem.UnknownElement, element.Name.LocalName));
                continue;
            }

            position++;
            var result = ReadHolding(element, knownSymbols);
            if (result.Problem is { } problem)
            {
                issues.Add(new ImportIssue(position, problem.Kind, problem.Detail));
            }
            else
            {
                holdings.Add(result.Holding!);
            }
        }

        return new HoldingsImport(holdings, issues);
    }

    private static HoldingsImport Failed(ImportProblem problem, string detail) =>
        new([], [new ImportIssue(0, problem, detail)]);

    private static (Holding? Holding, (ImportProblem Kind, string Detail)? Problem) ReadHolding(XElement element, IReadOnlySet<string> knownSymbols)
    {
        var symbol = Attribute(element, "symbol");
        if (symbol is null || symbol.Length == 0)
        {
            return (null, (ImportProblem.MissingAttribute, "symbol"));
        }

        if (!knownSymbols.Contains(symbol))
        {
            return (null, (ImportProblem.UnknownSymbol, symbol));
        }

        var amountText = Attribute(element, "amount");
        if (amountText is null)
        {
            return (null, (ImportProblem.MissingAttribute, "amount"));
        }

        if (!decimal.TryParse(amountText, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            return (null, (ImportProblem.InvalidNumber, amountText));
        }

        DateOnly? purchaseDate = null;
        if (Attribute(element, "purchaseDate") is { } dateText)
        {
            if (!DateOnly.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return (null, (ImportProblem.InvalidDate, dateText));
            }

            purchaseDate = date;
        }

        decimal? purchasePrice = null;
        if (Attribute(element, "purchasePrice") is { } priceText)
        {
            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out var price))
            {
                return (null, (ImportProblem.InvalidNumber, priceText));
            }

            purchasePrice = price;
        }

        var note = Attribute(element, "note");
        var institute = Attribute(element, "institute");
        var account = Attribute(element, "account");
        var holding = new Holding(
            Guid.NewGuid(),
            symbol,
            amount,
            purchaseDate,
            purchasePrice,
            string.IsNullOrEmpty(note) ? null : note,
            string.IsNullOrEmpty(institute) ? null : institute,
            string.IsNullOrEmpty(account) ? null : account);

        var problems = HoldingRules.Check(holding);
        if (problems.Count > 0)
        {
            var detail = problems[0] switch
            {
                HoldingProblem.AmountNotPositive => amountText,
                HoldingProblem.PurchasePriceNegative => Attribute(element, "purchasePrice") ?? "",
                HoldingProblem.InstituteTooLong => institute ?? "",
                HoldingProblem.AccountTooLong => account ?? "",
                _ => symbol,
            };
            return (null, (ToImportProblem(problems[0]), detail));
        }

        return (holding, null);
    }

    private static ImportProblem ToImportProblem(HoldingProblem problem) => problem switch
    {
        HoldingProblem.SymbolMissing => ImportProblem.MissingAttribute,
        HoldingProblem.AmountNotPositive => ImportProblem.AmountNotPositive,
        HoldingProblem.PurchasePriceNegative => ImportProblem.PurchasePriceNegative,
        HoldingProblem.InstituteTooLong => ImportProblem.InstituteTooLong,
        HoldingProblem.AccountTooLong => ImportProblem.AccountTooLong,
        _ => ImportProblem.NoteTooLong,
    };

    private static string? Attribute(XElement element, string name) =>
        element.Attribute(name)?.Value.Trim();
}

/// <summary>What is wrong with one part of an import. <see cref="Detail"/> is the value or name concerned.</summary>
public enum ImportProblem
{
    MalformedXml,
    WrongRoot,
    UnknownElement,
    MissingAttribute,
    InvalidNumber,
    InvalidDate,
    UnknownSymbol,
    AmountNotPositive,
    PurchasePriceNegative,
    NoteTooLong,
    InstituteTooLong,
    AccountTooLong,
}

/// <summary>One rejected part of an import. <see cref="Position"/> is 1-based among the holding elements; 0 is the file as a whole.</summary>
public sealed record ImportIssue(int Position, ImportProblem Problem, string Detail);

/// <summary>The holdings read from a file, and the parts that were rejected.</summary>
public sealed record HoldingsImport(IReadOnlyList<Holding> Holdings, IReadOnlyList<ImportIssue> Issues);
