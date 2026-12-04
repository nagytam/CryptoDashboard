namespace CryptoDashboard.Domain.Institutions;

/// <summary>
/// An institution's holding of one coin, as its own report states it. <see cref="Type"/> is "Company" or "ETF".
/// <see cref="Amount"/> is in whole coins, as of <see cref="AsOf"/>. <see cref="SourceUrl"/> is the page or filing the figure came from.
/// </summary>
public sealed record InstitutionalHolder(
    string Name,
    string Type,
    string Coin,
    decimal Amount,
    DateOnly AsOf,
    string SourceUrl);
