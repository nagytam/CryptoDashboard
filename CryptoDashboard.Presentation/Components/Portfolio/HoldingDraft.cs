using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Components;

/// <summary>
/// What the holding form holds when the user saves it. <see cref="EditingId"/> is the holding being edited, or null
/// for a new holding. <see cref="Custom"/> is true for a holding the user types in (its name and manual price) rather
/// than one priced from the data feed. <see cref="CostPrice"/> and, for a custom holding, the manual price are in <see cref="Currency"/>.
/// The page checks the values and stores them.
/// </summary>
public sealed record HoldingDraft(
    Guid? EditingId,
    string Symbol,
    decimal? Amount,
    DateOnly? PurchaseDate,
    decimal? CostPrice,
    string Note,
    string Institute = "",
    string Account = "",
    HoldingKind Kind = HoldingKind.Coin,
    bool Custom = false,
    string Name = "",
    decimal? ManualPrice = null,
    string Currency = "USD",
    string Isin = "",
    string StockExchange = "");
