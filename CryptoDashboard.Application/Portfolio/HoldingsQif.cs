using System.Globalization;
using System.Text;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The holdings as a QIF investment list (Quicken Interchange Format, "!Type:Invst"). QIF records transactions, not
/// positions, so each holding is written as one "Buy" record of its amount, on its purchase date, at its cost price. That
/// keeps the purchase date and the cost, which a reader can turn back into holdings.
/// <para>
/// QIF has no currency, so a cost price is written, and read back, as US dollars: a holding whose currency is not USD is
/// written without its cost. A holding without a purchase date or a cost has no such field. A custom holding (one with
/// no symbol) has no security in QIF and is left out. The institute and the account are not part of a QIF record.
/// </para>
/// </summary>
public static class HoldingsQif
{
    private const string Account = "CryptoDashboard";
    private const string DateFormat = "MM/dd/yyyy";

    private static readonly string[] DateFormats =
    [
        "M/d/yy", "M/d\\'yy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd",
    ];

    /// <summary>The QIF text of the priced holdings, as one account of investment transactions.</summary>
    public static string Export(IEnumerable<HoldingLine> lines)
    {
        var text = new StringBuilder();
        text.Append("!Option:AutoSwitch\r\n!Account\r\n").Append('N').Append(Account).Append("\r\nTInvst\r\n^\r\n");
        text.Append("!Type:Invst\r\n");

        foreach (var holding in lines.Select(line => line.Holding).Where(holding => !holding.IsCustom))
        {
            if (holding.PurchaseDate is { } date)
            {
                text.Append('D').Append(date.ToString(DateFormat, CultureInfo.InvariantCulture)).Append("\r\n");
            }

            text.Append("NBuy\r\n");
            text.Append('Y').Append(holding.Symbol).Append("\r\n");
            text.Append('Q').Append(Number(holding.Amount)).Append("\r\n");

            if (holding.CostPrice is { } cost && holding.Currency == "USD")
            {
                text.Append('I').Append(Number(cost)).Append("\r\n");
                text.Append('T').Append(Number(cost * holding.Amount)).Append("\r\n");
            }

            if (!string.IsNullOrEmpty(holding.Note))
            {
                text.Append('M').Append(OneLine(holding.Note)).Append("\r\n");
            }

            text.Append("^\r\n");
        }

        return text.ToString();
    }

    /// <summary>
    /// Reads the holdings from the "Buy" records of QIF investment transactions. Other actions (sells, dividends and so
    /// on) are reported, since a sale would change the holding it sells. A file with no "!Type:" line is refused.
    /// </summary>
    public static HoldingsImport Import(string text, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
    {
        var holdings = new List<Holding>();
        var issues = new List<ImportIssue>();
        var fields = new List<(char Code, string Value)>();
        var position = 0;
        var sawType = false;
        var investments = false;
        var header = false;
        var reportedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void Flush()
        {
            if (fields.Count > 0 && !header && investments)
            {
                position++;
                ReadRecord(fields, position, knownSymbols, holdings, issues);
            }

            fields.Clear();
            header = false;
        }

        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.StartsWith('!'))
            {
                if (line.StartsWith("!Type:", StringComparison.OrdinalIgnoreCase))
                {
                    sawType = true;
                    var type = line["!Type:".Length..].Trim();
                    investments = type.Equals("Invst", StringComparison.OrdinalIgnoreCase);
                    if (!investments && reportedTypes.Add(type))
                    {
                        issues.Add(new ImportIssue(0, ImportProblem.UnsupportedType, type));
                    }
                }
                else if (line.StartsWith("!Account", StringComparison.OrdinalIgnoreCase))
                {
                    header = true;
                }

                continue;
            }

            if (line == "^")
            {
                Flush();
                continue;
            }

            fields.Add((line[0], line[1..].Trim()));
        }

        Flush();

        if (!sawType)
        {
            return new HoldingsImport([], [new ImportIssue(0, ImportProblem.NotThisFormat, "QIF")]);
        }

        return new HoldingsImport(holdings, issues);
    }

    private static void ReadRecord(
        List<(char Code, string Value)> fields,
        int position,
        IReadOnlyDictionary<string, HoldingKind> knownSymbols,
        List<Holding> holdings,
        List<ImportIssue> issues)
    {
        string? Field(char code) => fields.FirstOrDefault(field => field.Code == code).Value is { Length: > 0 } value ? value : null;

        var action = Field('N') ?? "";
        if (!action.Equals("Buy", StringComparison.OrdinalIgnoreCase))
        {
            issues.Add(new ImportIssue(position, ImportProblem.UnsupportedAction, action));
            return;
        }

        var security = Field('Y');
        if (security is null)
        {
            issues.Add(new ImportIssue(position, ImportProblem.MissingAttribute, "Y"));
            return;
        }

        var dateText = Field('D');
        string? isoDate = null;
        if (dateText is not null)
        {
            if (!DateOnly.TryParseExact(dateText, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                issues.Add(new ImportIssue(position, ImportProblem.InvalidDate, dateText));
                return;
            }

            isoDate = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        var result = HoldingReader.Read(new HoldingRecord(
            Symbol: security.ToUpperInvariant(),
            Amount: Field('Q'),
            PurchaseDate: isoDate,
            CostPrice: Field('I'),
            Note: Field('M')), knownSymbols);

        if (result.Problem is { } problem)
        {
            issues.Add(new ImportIssue(position, problem, result.Detail));
        }
        else
        {
            holdings.Add(result.Holding!);
        }
    }

    private static string Number(decimal value) => value.ToString("0.##########", CultureInfo.InvariantCulture);

    private static string OneLine(string text) => text.Replace("\r", " ").Replace("\n", " ");
}
