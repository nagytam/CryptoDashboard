using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>
/// The price history as the assistant sees it: <see cref="Coins"/> are the coins of the daily source chosen in Settings,
/// not always the default source. Everything else is passed through unchanged.
/// </summary>
public sealed class SelectedDailyPriceHistory(IPriceHistory inner, ActiveDailySource active) : IPriceHistory
{
    public IReadOnlyList<CoinHistory> Coins => inner.CoinsFrom(active.Name);

    public IReadOnlyList<CoinHistory> CoinsFrom(string sourceName) => inner.CoinsFrom(sourceName);

    public DateTime? LastUpdatedUtc => inner.LastUpdatedUtc;
}
