namespace CryptoDashboard.Domain.Portfolio;

/// <summary>The kind of asset a holding is. A coin is always priced from the data feed.</summary>
public enum HoldingKind
{
    Coin,
    Stock,
    Fund,
}

/// <summary>
/// One position the user holds: an amount of an asset, optionally with the day and the USD price it was bought at.
/// <see cref="Symbol"/> is the application's symbol: a coin's trading pair (e.g. "BTCUSDT"), or a stock's ticker from the
/// stock data feed (e.g. "NESN.SW"), which is priced from that feed. A custom holding has no symbol: it is a stock or a
/// fund the feed does not know, with its <see cref="Name"/> and a <see cref="ManualPrice"/> the user typed in.
/// The purchase fields are optional; without them the holding is valued but its profit or loss is not computed.
/// <see cref="Institute"/> and <see cref="Account"/> are optional labels for where the position is held.
/// </summary>
public sealed record Holding(
    Guid Id,
    string Symbol,
    decimal Amount,
    DateOnly? PurchaseDate,
    decimal? PurchasePrice,
    string? Note,
    string? Institute = null,
    string? Account = null,
    HoldingKind Kind = HoldingKind.Coin,
    string? Name = null,
    decimal? ManualPrice = null)
{
    /// <summary>True for a holding with no feed symbol: its price is the manual price.</summary>
    public bool IsCustom => string.IsNullOrWhiteSpace(Symbol);
}

/// <summary>What is wrong with a holding. The presentation layer turns each value into a sentence.</summary>
public enum HoldingProblem
{
    SymbolMissing,
    AmountNotPositive,
    PurchasePriceNegative,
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

    /// <summary>The longest institute, account or custom name a holding can carry, in characters.</summary>
    public const int MaxLabelLength = 100;

    /// <summary>
    /// The key a holding is priced under: its symbol for a feed-priced holding, and its id for a custom one, so two
    /// custom holdings never share a price.
    /// </summary>
    public static string PriceKey(Holding holding) =>
        holding.IsCustom ? "custom:" + holding.Id.ToString("N") : holding.Symbol;

    /// <summary>
    /// True when two holdings describe the same position, whatever their ids: the same coin, amount, dates, prices
    /// and note. An import that is run twice finds every holding already held.
    /// </summary>
    public static bool IsSameHolding(Holding a, Holding b) =>
        string.Equals(a.Symbol, b.Symbol, StringComparison.Ordinal)
        && a.Amount == b.Amount
        && a.PurchaseDate == b.PurchaseDate
        && a.PurchasePrice == b.PurchasePrice
        && string.Equals(a.Note ?? "", b.Note ?? "", StringComparison.Ordinal)
        && string.Equals(a.Institute ?? "", b.Institute ?? "", StringComparison.Ordinal)
        && string.Equals(a.Account ?? "", b.Account ?? "", StringComparison.Ordinal)
        && a.Kind == b.Kind
        && string.Equals(a.Name ?? "", b.Name ?? "", StringComparison.Ordinal)
        && a.ManualPrice == b.ManualPrice;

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

        if (holding.PurchasePrice is < 0)
        {
            problems.Add(HoldingProblem.PurchasePriceNegative);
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
