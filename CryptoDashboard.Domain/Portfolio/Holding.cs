using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Domain.Stocks;

namespace CryptoDashboard.Domain.Portfolio;

/// <summary>The kind of asset a holding is. A coin is always priced from the data feed.</summary>
public enum HoldingKind
{
    Coin,
    Stock,
    Fund,
}

/// <summary>
/// One position the user holds: an amount of an asset, optionally with the day and the price it was bought at.
/// <see cref="Symbol"/> is the application's symbol: a coin's trading pair (e.g. "BTCUSDT"), or a stock's ticker from the
/// stock data feed (e.g. "NESN.SW"), which is priced from that feed. A custom holding has no symbol: it is a stock or a
/// fund the feed does not know, with its <see cref="Name"/> and a <see cref="ManualPrice"/> the user typed in.
/// The purchase fields are optional; without a <see cref="CostPrice"/> the holding is valued but its profit or loss is
/// not computed. <see cref="CostPrice"/> and, for a custom holding, <see cref="ManualPrice"/> are in <see cref="Currency"/>,
/// an ISO 4217 code such as "USD" or "EUR".
/// <see cref="Institute"/> and <see cref="Account"/> are optional labels for where the position is held.
/// <see cref="Isin"/> and <see cref="StockExchange"/> are optional identifiers of a stock.
/// </summary>
public sealed record Holding(
    Guid Id,
    string Symbol,
    decimal Amount,
    DateOnly? PurchaseDate,
    decimal? CostPrice,
    string? Note,
    string? Institute = null,
    string? Account = null,
    HoldingKind Kind = HoldingKind.Coin,
    string? Name = null,
    decimal? ManualPrice = null,
    string Currency = "USD",
    string? Isin = null,
    string? StockExchange = null)
{
    /// <summary>True for a holding with no feed symbol: its price is the manual price.</summary>
    public bool IsCustom => string.IsNullOrWhiteSpace(Symbol);
}

/// <summary>What is wrong with a holding. The presentation layer turns each value into a sentence.</summary>
public enum HoldingProblem
{
    SymbolMissing,
    AmountNotPositive,
    CostPriceNegative,
    CurrencyInvalid,
    IsinInvalid,
    StockExchangeTooLong,
    NoteTooLong,
    InstituteTooLong,
    AccountTooLong,
    NameMissing,
    NameTooLong,
    ManualPriceMissing,
    ManualPriceNegative,
}

public static class HoldingRules
{
    /// <summary>The longest note a holding can carry, in characters.</summary>
    public const int MaxNoteLength = 200;

    /// <summary>The longest institute, account, stock exchange or custom name a holding can carry, in characters.</summary>
    public const int MaxLabelLength = 100;

    /// <summary>
    /// The key a holding is priced under: its symbol for a feed-priced holding, and its id for a custom one, so two
    /// custom holdings never share a price.
    /// </summary>
    public static string PriceKey(Holding holding) =>
        holding.IsCustom ? "custom:" + holding.Id.ToString("N") : holding.Symbol;

    /// <summary>
    /// The currency the holding's price is quoted in: a custom holding's own currency, the exchange currency of a
    /// feed-priced stock, and US dollars for a coin.
    /// </summary>
    public static string PriceCurrency(Holding holding)
    {
        if (holding.IsCustom)
        {
            return holding.Currency;
        }

        return holding.Kind == HoldingKind.Stock ? StockCurrencies.Of(holding.Symbol) : CurrencyConversion.HubCurrency;
    }

    /// <summary>
    /// The values an entry field suggests: the distinct non-blank ones, trimmed and in alphabetical order, so a name
    /// typed once is offered again without its case or spacing repeating it.
    /// </summary>
    public static IReadOnlyList<string> Suggestions(IEnumerable<string?> values) =>
        values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>
    /// True when two holdings describe the same position, whatever their ids: the same coin, amount, dates, prices
    /// and note. An import that is run twice finds every holding already held.
    /// </summary>
    public static bool IsSameHolding(Holding a, Holding b) =>
        string.Equals(a.Symbol, b.Symbol, StringComparison.Ordinal)
        && a.Amount == b.Amount
        && a.PurchaseDate == b.PurchaseDate
        && a.CostPrice == b.CostPrice
        && string.Equals(a.Currency, b.Currency, StringComparison.Ordinal)
        && string.Equals(a.Note ?? "", b.Note ?? "", StringComparison.Ordinal)
        && string.Equals(a.Institute ?? "", b.Institute ?? "", StringComparison.Ordinal)
        && string.Equals(a.Account ?? "", b.Account ?? "", StringComparison.Ordinal)
        && a.Kind == b.Kind
        && string.Equals(a.Name ?? "", b.Name ?? "", StringComparison.Ordinal)
        && a.ManualPrice == b.ManualPrice
        && string.Equals(a.Isin ?? "", b.Isin ?? "", StringComparison.Ordinal)
        && string.Equals(a.StockExchange ?? "", b.StockExchange ?? "", StringComparison.Ordinal);

    /// <summary>True when the text is an ISO 4217 style currency code: three upper-case ASCII letters.</summary>
    public static bool IsCurrencyCode(string text) =>
        text.Length == 3 && text.All(char.IsAsciiLetterUpper);

    /// <summary>
    /// True when the text is a valid ISIN (ISO 6166): twelve upper-case letters and digits, two letters for the country
    /// first, and a check digit at the end that makes the expanded number pass the Luhn test.
    /// </summary>
    public static bool IsValidIsin(string text)
    {
        if (text.Length != 12
            || !char.IsAsciiLetterUpper(text[0])
            || !char.IsAsciiLetterUpper(text[1])
            || !text.All(character => char.IsAsciiDigit(character) || char.IsAsciiLetterUpper(character)))
        {
            return false;
        }

        // Each letter becomes its two-digit value (A = 10 ... Z = 35); the digits stay as they are.
        var digits = new List<int>();
        foreach (var character in text)
        {
            if (char.IsAsciiLetterUpper(character))
            {
                var value = character - 'A' + 10;
                digits.Add(value / 10);
                digits.Add(value % 10);
            }
            else
            {
                digits.Add(character - '0');
            }
        }

        // The Luhn test: every second digit from the right is doubled, and the sum must be a multiple of ten.
        var sum = 0;
        for (var i = 0; i < digits.Count; i++)
        {
            var digit = digits[digits.Count - 1 - i];
            if (i % 2 == 1)
            {
                digit *= 2;
                digit = digit > 9 ? digit - 9 : digit;
            }

            sum += digit;
        }

        return sum % 10 == 0;
    }

    /// <summary>Every rule the holding breaks. Empty when the holding is valid.</summary>
    public static IReadOnlyList<HoldingProblem> Check(Holding holding)
    {
        var problems = new List<HoldingProblem>();
        if (holding.IsCustom && holding.Kind == HoldingKind.Coin)
        {
            // A coin is always priced from the feed, so a coin without a symbol is refused as it is.
            problems.Add(HoldingProblem.SymbolMissing);
        }
        else if (holding.IsCustom)
        {
            if (string.IsNullOrWhiteSpace(holding.Name))
            {
                problems.Add(HoldingProblem.NameMissing);
            }
            else if (holding.Name.Length > MaxLabelLength)
            {
                problems.Add(HoldingProblem.NameTooLong);
            }

            if (holding.ManualPrice is null)
            {
                problems.Add(HoldingProblem.ManualPriceMissing);
            }
            else if (holding.ManualPrice < 0)
            {
                problems.Add(HoldingProblem.ManualPriceNegative);
            }
        }

        if (holding.Amount <= 0)
        {
            problems.Add(HoldingProblem.AmountNotPositive);
        }

        if (holding.CostPrice is < 0)
        {
            problems.Add(HoldingProblem.CostPriceNegative);
        }

        if (!IsCurrencyCode(holding.Currency))
        {
            problems.Add(HoldingProblem.CurrencyInvalid);
        }

        if (holding.Isin is { Length: > 0 } isin && !IsValidIsin(isin))
        {
            problems.Add(HoldingProblem.IsinInvalid);
        }

        if (holding.StockExchange is { Length: > MaxLabelLength })
        {
            problems.Add(HoldingProblem.StockExchangeTooLong);
        }

        if (holding.Note is { Length: > MaxNoteLength })
        {
            problems.Add(HoldingProblem.NoteTooLong);
        }

        if (holding.Institute is { Length: > MaxLabelLength })
        {
            problems.Add(HoldingProblem.InstituteTooLong);
        }

        if (holding.Account is { Length: > MaxLabelLength })
        {
            problems.Add(HoldingProblem.AccountTooLong);
        }

        return problems;
    }
}
