using System.Globalization;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The XML file that carries the holdings in and out of the browser. Each holding is one element:
/// <code>
/// &lt;holdings version="1"&gt;
///   &lt;holding kind="coin" symbol="BTCUSDT" amount="0.5" purchaseDate="2026-01-15" costPrice="42000.5" currency="USD" note="Cold storage" institute="Example Bank" account="Savings"/&gt;
///   &lt;holding kind="stock" symbol="NESN.SW" amount="10" costPrice="90" currency="CHF" isin="CH0038863350" stockExchange="SIX Swiss Exchange"/&gt;
///   &lt;holding kind="stock" symbol="NESN.SW" amount="10"/&gt;
///   &lt;holding kind="fund" name="Example Index Fund" manualPrice="131.2" amount="40"/&gt;
/// &lt;/holdings&gt;
/// </code>
/// Numbers use the invariant culture (a dot as the decimal separator) and dates are yyyy-MM-dd. A holding with a
/// <c>symbol</c> is priced from the feed, and <c>kind</c> (coin, stock or fund) is taken from the feed when it is
/// missing; a holding without one is a custom stock or fund, which needs a <c>name</c> and a <c>manualPrice</c>. Only
/// <c>amount</c> and the symbol or the name are required; the other attributes are optional. <c>costPrice</c> and a
/// custom holding's <c>manualPrice</c> are in <c>currency</c>, a three-letter code that is USD when it is missing. A file that has <c>purchasePrice</c> instead
/// of <c>costPrice</c> is read as a cost price in USD. A file without <c>kind</c> is read as coins, as before.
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
            var element = new XElement(HoldingName, new XAttribute("kind", KindText(holding.Kind)));
            if (holding.IsCustom)
            {
                element.Add(new XAttribute("name", holding.Name ?? ""));
                if (holding.ManualPrice is { } manual)
                {
                    element.Add(new XAttribute("manualPrice", manual.ToString(CultureInfo.InvariantCulture)));
                }
            }
            else
            {
                element.Add(new XAttribute("symbol", holding.Symbol));
            }

            element.Add(new XAttribute("amount", holding.Amount.ToString(CultureInfo.InvariantCulture)));

            if (holding.PurchaseDate is { } date)
            {
                element.Add(new XAttribute("purchaseDate", date.ToString(DateFormat, CultureInfo.InvariantCulture)));
            }

            if (holding.CostPrice is { } price)
            {
                element.Add(new XAttribute("costPrice", price.ToString(CultureInfo.InvariantCulture)));
            }

            // A custom holding's manual price is in its currency too, so the currency is written for it even without a cost.
            if (holding.CostPrice is not null || holding.IsCustom)
            {
                element.Add(new XAttribute("currency", holding.Currency));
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

            if (!string.IsNullOrEmpty(holding.Isin))
            {
                element.Add(new XAttribute("isin", holding.Isin));
            }

            if (!string.IsNullOrEmpty(holding.StockExchange))
            {
                element.Add(new XAttribute("stockExchange", holding.StockExchange));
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
    /// <paramref name="knownSymbols"/>, with the kind the feed gives them. DTDs are refused, so the file cannot pull in
    /// external content.
    /// </summary>
    public static HoldingsImport Import(string xml, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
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

    private static (Holding? Holding, (ImportProblem Kind, string Detail)? Problem) ReadHolding(XElement element, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
    {
        var kindText = Attribute(element, "kind");
        HoldingKind? stated = null;
        if (kindText is not null)
        {
            if (!TryParseKind(kindText, out var parsed))
            {
                return (null, (ImportProblem.UnknownKind, kindText));
            }

            stated = parsed;
        }

        var symbol = Attribute(element, "symbol") ?? "";
        HoldingKind kind;
        string? name = null;
        decimal? manualPrice = null;
        if (symbol.Length > 0)
        {
            if (!knownSymbols.TryGetValue(symbol, out var known) || (stated is { } claimed && claimed != known))
            {
                return (null, (ImportProblem.UnknownSymbol, symbol));
            }

            kind = known;
        }
        else
        {
            // A custom holding is a stock or a fund entered by hand: a coin is always priced from the feed.
            if (stated is null or HoldingKind.Coin)
            {
                return (null, (ImportProblem.MissingAttribute, "symbol"));
            }

            kind = stated.Value;
            name = Attribute(element, "name");
            if (string.IsNullOrEmpty(name))
            {
                return (null, (ImportProblem.MissingAttribute, "name"));
            }

            var manualText = Attribute(element, "manualPrice");
            if (manualText is null)
            {
                return (null, (ImportProblem.MissingAttribute, "manualPrice"));
            }

            if (!decimal.TryParse(manualText, NumberStyles.Number, CultureInfo.InvariantCulture, out var manual))
            {
                return (null, (ImportProblem.InvalidNumber, manualText));
            }

            manualPrice = manual;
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

        // A file exported before the cost price had a currency kept it as "purchasePrice", in US dollars.
        var costText = Attribute(element, "costPrice") ?? Attribute(element, "purchasePrice");
        decimal? costPrice = null;
        if (costText is not null)
        {
            if (!decimal.TryParse(costText, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost))
            {
                return (null, (ImportProblem.InvalidNumber, costText));
            }

            costPrice = cost;
        }

        var currency = Attribute(element, "currency")?.ToUpperInvariant() ?? CurrencyConversion.HubCurrency;
        var isin = Attribute(element, "isin")?.ToUpperInvariant();
        var stockExchange = Attribute(element, "stockExchange");
        var note = Attribute(element, "note");
        var institute = Attribute(element, "institute");
        var account = Attribute(element, "account");
        var holding = new Holding(
            Guid.NewGuid(),
            symbol,
            amount,
            purchaseDate,
            costPrice,
            string.IsNullOrEmpty(note) ? null : note,
            string.IsNullOrEmpty(institute) ? null : institute,
            string.IsNullOrEmpty(account) ? null : account,
            kind,
            name,
            manualPrice,
            currency,
            string.IsNullOrEmpty(isin) ? null : isin,
            string.IsNullOrEmpty(stockExchange) ? null : stockExchange);

        var problems = HoldingRules.Check(holding);
        if (problems.Count > 0)
        {
            var detail = problems[0] switch
            {
                HoldingProblem.AmountNotPositive => amountText,
                HoldingProblem.CostPriceNegative => costText ?? "",
                HoldingProblem.CurrencyInvalid => currency,
                HoldingProblem.IsinInvalid => isin ?? "",
                HoldingProblem.StockExchangeTooLong => stockExchange ?? "",
                HoldingProblem.InstituteTooLong => institute ?? "",
                HoldingProblem.AccountTooLong => account ?? "",
                HoldingProblem.NameTooLong => name ?? "",
                HoldingProblem.ManualPriceNegative => Attribute(element, "manualPrice") ?? "",
                _ => symbol,
            };
            return (null, (ToImportProblem(problems[0]), detail));
        }

        return (holding, null);
    }

    private static ImportProblem ToImportProblem(HoldingProblem problem) => problem switch
    {
        HoldingProblem.SymbolMissing => ImportProblem.MissingAttribute,
        HoldingProblem.NameMissing => ImportProblem.MissingAttribute,
        HoldingProblem.ManualPriceMissing => ImportProblem.MissingAttribute,
        HoldingProblem.AmountNotPositive => ImportProblem.AmountNotPositive,
        HoldingProblem.CostPriceNegative => ImportProblem.CostPriceNegative,
        HoldingProblem.CurrencyInvalid => ImportProblem.CurrencyInvalid,
        HoldingProblem.IsinInvalid => ImportProblem.IsinInvalid,
        HoldingProblem.StockExchangeTooLong => ImportProblem.StockExchangeTooLong,
        HoldingProblem.ManualPriceNegative => ImportProblem.ManualPriceNegative,
        HoldingProblem.InstituteTooLong => ImportProblem.InstituteTooLong,
        HoldingProblem.AccountTooLong => ImportProblem.AccountTooLong,
        HoldingProblem.NameTooLong => ImportProblem.NameTooLong,
        _ => ImportProblem.NoteTooLong,
    };

    /// <summary>The attribute value of a kind: coin, stock or fund.</summary>
    public static string KindText(HoldingKind kind) => kind switch
    {
        HoldingKind.Stock => "stock",
        HoldingKind.Fund => "fund",
        _ => "coin",
    };

    private static bool TryParseKind(string text, out HoldingKind kind)
    {
        switch (text.ToLowerInvariant())
        {
            case "coin":
                kind = HoldingKind.Coin;
                return true;
            case "stock":
                kind = HoldingKind.Stock;
                return true;
            case "fund":
                kind = HoldingKind.Fund;
                return true;
            default:
                kind = HoldingKind.Coin;
                return false;
        }
    }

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
    UnknownKind,
    AmountNotPositive,
    CostPriceNegative,
    CurrencyInvalid,
    IsinInvalid,
    StockExchangeTooLong,
    ManualPriceNegative,
    NoteTooLong,
    InstituteTooLong,
    AccountTooLong,
    NameTooLong,
}

/// <summary>One rejected part of an import. <see cref="Position"/> is 1-based among the holding elements; 0 is the file as a whole.</summary>
public sealed record ImportIssue(int Position, ImportProblem Problem, string Detail);

/// <summary>The holdings read from a file, and the parts that were rejected.</summary>
public sealed record HoldingsImport(IReadOnlyList<Holding> Holdings, IReadOnlyList<ImportIssue> Issues);
