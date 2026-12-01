using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: where the historical exchange rates come from. The infrastructure layer decides how they are stored.</summary>
public interface IExchangeRateHistory
{
    /// <summary>
    /// The daily exchange rate series, each quoted in or against US dollars (EUR to USD, USD to JPY, ...). Empty when no
    /// data is available.
    /// </summary>
    IReadOnlyList<ExchangeRateHistory> Series { get; }
}
