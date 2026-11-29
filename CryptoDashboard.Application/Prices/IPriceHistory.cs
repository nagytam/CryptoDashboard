using CryptoDashboard.Domain.Prices;

namespace CryptoDashboard.Application.Prices;

/// <summary>Port: where the daily price history comes from. The infrastructure layer decides how it is stored.</summary>
public interface IPriceHistory
{
    /// <summary>The coins of the default daily source, Yahoo Finance.</summary>
    IReadOnlyList<CoinHistory> Coins { get; }

    /// <summary>The coins of one daily source, by its name, as the settings store it. Empty when no history exists for it.</summary>
    IReadOnlyList<CoinHistory> CoinsFrom(string sourceName);

    /// <summary>UTC time at which the prices last changed, or null when unknown.</summary>
    DateTime? LastUpdatedUtc { get; }
}
