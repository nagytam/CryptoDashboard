using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>Port: where the daily price history comes from. The infrastructure layer decides how it is stored.</summary>
public interface IPriceHistory
{
    IReadOnlyList<CoinHistory> Coins { get; }

    /// <summary>UTC time at which the prices last changed, or null when unknown.</summary>
    DateTime? LastUpdatedUtc { get; }
}
