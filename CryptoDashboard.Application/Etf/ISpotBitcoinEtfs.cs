using CryptoDashboard.Domain.Etf;

namespace CryptoDashboard.Application.Etf;

/// <summary>Port: the daily closing price and volume of each spot Bitcoin ETF, oldest first.</summary>
public interface ISpotBitcoinEtfs
{
    IReadOnlyList<SpotBitcoinEtfDay> History { get; }
}
