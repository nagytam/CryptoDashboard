using CryptoDashboard.Domain.Portfolio;

namespace CryptoDashboard.Components;

/// <summary>
/// What the income form holds when the user saves it. <see cref="HoldingId"/> is the holding that paid, which is
/// <see cref="Guid.Empty"/> when none was chosen. <see cref="Date"/> and <see cref="Amount"/> are null when blank.
/// The page checks the values and stores them.
/// </summary>
public sealed record IncomeDraft(Guid HoldingId, DateOnly? Date, decimal? Amount, IncomeKind Kind, string Note);
