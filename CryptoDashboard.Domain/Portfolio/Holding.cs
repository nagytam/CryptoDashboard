namespace CryptoDashboard.Domain.Portfolio;

/// <summary>
/// One position the user holds: an amount of a coin, optionally with the day and the USD price it was bought at.
/// <see cref="Symbol"/> is the application's symbol (e.g. "BTCUSDT"). The purchase fields are optional; without them
/// the holding is valued but its profit or loss is not computed.
/// </summary>
public sealed record Holding(
    Guid Id,
    string Symbol,
    decimal Amount,
    DateOnly? PurchaseDate,
    decimal? PurchasePrice,
    string? Note);

/// <summary>What is wrong with a holding. The presentation layer turns each value into a sentence.</summary>
public enum HoldingProblem
{
    SymbolMissing,
    AmountNotPositive,
    PurchasePriceNegative,
    NoteTooLong,
}

public static class HoldingRules
{
    /// <summary>The longest note a holding can carry, in characters.</summary>
    public const int MaxNoteLength = 200;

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

        return problems;
    }
}
