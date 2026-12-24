using System.Globalization;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Application.Portfolio;

/// <summary>
/// The text of one holding as a file gives it, before it is checked. A null field is absent from the file; the
/// numbers and the date are in the invariant form (a dot as the decimal separator, yyyy-MM-dd).
/// </summary>
public sealed record HoldingRecord(
    string? Symbol = null,
    string? Kind = null,
    string? Name = null,
    string? ManualPrice = null,
    string? Amount = null,
    string? PurchaseDate = null,
    string? CostPrice = null,
    string? Currency = null,
    string? Isin = null,
    string? StockExchange = null,
    string? Note = null,
    string? Institute = null,
    string? Account = null);

/// <summary>The outcome of reading one holding: the holding, or the problem and the value it concerns.</summary>
public sealed record HoldingReadResult(Holding? Holding, ImportProblem? Problem, string Detail);

/// <summary>
/// The rules every import format applies to one holding. XML, CSV, OFX and QIF each turn their own syntax into a
/// <see cref="HoldingRecord"/> and then come through here, so the same file content is accepted or refused the same way.
/// </summary>
public static class HoldingReader
{
    private const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Builds a holding from a record. Symbols must be in <paramref name="knownSymbols"/>, with the kind the feed gives
    /// them. A record without a symbol is a custom stock or fund, which needs a name and a manual price.
    /// </summary>
    public static HoldingReadResult Read(HoldingRecord record, IReadOnlyDictionary<string, HoldingKind> knownSymbols)
    {
        HoldingKind? stated = null;
        if (record.Kind is { } kindText)
        {
            if (!TryParseKind(kindText, out var parsed))
            {
                return Refused(ImportProblem.UnknownKind, kindText);
            }

            stated = parsed;
        }

        var symbol = record.Symbol ?? "";
        HoldingKind kind;
        string? name = null;
        decimal? manualPrice = null;
        if (symbol.Length > 0)
        {
            if (!knownSymbols.TryGetValue(symbol, out var known) || (stated is { } claimed && claimed != known))
            {
                return Refused(ImportProblem.UnknownSymbol, symbol);
            }

            kind = known;
        }
        else
        {
            // A custom holding is a stock or a fund entered by hand: a coin is always priced from the feed.
            if (stated is null or HoldingKind.Coin)
            {
                return Refused(ImportProblem.MissingAttribute, "symbol");
            }

            kind = stated.Value;
            name = record.Name;
            if (string.IsNullOrEmpty(name))
            {
                return Refused(ImportProblem.MissingAttribute, "name");
            }

            if (record.ManualPrice is null)
            {
                return Refused(ImportProblem.MissingAttribute, "manualPrice");
            }

            if (!decimal.TryParse(record.ManualPrice, NumberStyles.Number, CultureInfo.InvariantCulture, out var manual))
            {
                return Refused(ImportProblem.InvalidNumber, record.ManualPrice);
            }

            manualPrice = manual;
        }

        if (record.Amount is null)
        {
            return Refused(ImportProblem.MissingAttribute, "amount");
        }

        if (!decimal.TryParse(record.Amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            return Refused(ImportProblem.InvalidNumber, record.Amount);
        }

        DateOnly? purchaseDate = null;
        if (record.PurchaseDate is { } dateText)
        {
            if (!DateOnly.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return Refused(ImportProblem.InvalidDate, dateText);
            }

            purchaseDate = date;
        }

        decimal? costPrice = null;
        if (record.CostPrice is { } costText)
        {
            if (!decimal.TryParse(costText, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost))
            {
                return Refused(ImportProblem.InvalidNumber, costText);
            }

            costPrice = cost;
        }

        var currency = record.Currency?.ToUpperInvariant() ?? CurrencyConversion.HubCurrency;
        var isin = record.Isin?.ToUpperInvariant();
        var holding = new Holding(
            Guid.NewGuid(),
            symbol,
            amount,
            purchaseDate,
            costPrice,
            Presence(record.Note),
            Presence(record.Institute),
            Presence(record.Account),
            kind,
            name,
            manualPrice,
            currency,
            Presence(isin),
            Presence(record.StockExchange));

        var problems = HoldingRules.Check(holding);
        if (problems.Count > 0)
        {
            var detail = problems[0] switch
            {
                HoldingProblem.AmountNotPositive => record.Amount,
                HoldingProblem.CostPriceNegative => record.CostPrice ?? "",
                HoldingProblem.CurrencyInvalid => currency,
                HoldingProblem.IsinInvalid => isin ?? "",
                HoldingProblem.StockExchangeTooLong => record.StockExchange ?? "",
                HoldingProblem.InstituteTooLong => record.Institute ?? "",
                HoldingProblem.AccountTooLong => record.Account ?? "",
                HoldingProblem.NameTooLong => name ?? "",
                HoldingProblem.ManualPriceNegative => record.ManualPrice ?? "",
                _ => symbol,
            };
            return Refused(ToImportProblem(problems[0]), detail);
        }

        return new HoldingReadResult(holding, null, "");
    }

    /// <summary>The attribute value of a kind: coin, stock or fund.</summary>
    public static string KindText(HoldingKind kind) => kind switch
    {
        HoldingKind.Stock => "stock",
        HoldingKind.Fund => "fund",
        _ => "coin",
    };

    /// <summary>Reads a kind name (coin, stock or fund), in any letter case.</summary>
    public static bool TryParseKind(string text, out HoldingKind kind)
    {
        switch (text.Trim().ToLowerInvariant())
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

    private static HoldingReadResult Refused(ImportProblem problem, string detail) => new(null, problem, detail);

    private static string? Presence(string? text) => string.IsNullOrEmpty(text) ? null : text;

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
}
