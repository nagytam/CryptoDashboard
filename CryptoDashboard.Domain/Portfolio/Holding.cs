namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// One position the user holds: an amount of a coin, optionally with the day and the USD price it was bought at.
/// <see cref="Symbol"/> is the application's symbol (e.g. "BTCUSDT"). The purchase fields are optional; without them
/// the holding is valued but its profit or loss is not computed. <see cref="Institute"/> and <see cref="Account"/>
/// are optional labels for where the position is held.
/// </summary>
public sealed record Holding(
    Guid Id,
    string Symbol,
    decimal Amount,
    DateOnly? PurchaseDate,
    decimal? PurchasePrice,
    string? Note,
    string? Institute = null,
    string? Account = null);

/// <summary>What is wrong with a holding. The presentation layer turns each value into a sentence.</summary>
public enum HoldingProblem
{
    SymbolMissing,
    AmountNotPositive,
    PurchasePriceNegative,
    NoteTooLong,
    InstituteTooLong,
    AccountTooLong,
}

public static class HoldingRules
{
    /// <summary>The longest note a holding can carry, in characters.</summary>
    public const int MaxNoteLength = 200;

    /// <summary>The longest institute or account name a holding can carry, in characters.</summary>
    public const int MaxLabelLength = 100;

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
        && string.Equals(a.Account ?? "", b.Account ?? "", StringComparison.Ordinal);

    /// <summary>Every rule the holding breaks. Empty when the holding is valid.</summary>
    public static IReadOnlyList<HoldingProblem> Check(Holding holding)
    {
        var problems = new List<HoldingProblem>();
        if (string.IsNullOrWhiteSpace(holding.Symbol))
        {
            problems.Add(HoldingProblem.SymbolMissing);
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
