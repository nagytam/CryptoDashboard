using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Components;

/// <summary>
/// What the holding form holds when the user saves it. <see cref="EditingId"/> is the holding being edited, or null
/// for a new holding. The page checks the values and stores them.
/// </summary>
public sealed record HoldingDraft(
    Guid? EditingId,
    string Symbol,
    decimal? Amount,
    DateOnly? PurchaseDate,
    decimal? PurchasePrice,
    string Note,
    string Institute = "",
    string Account = "");
