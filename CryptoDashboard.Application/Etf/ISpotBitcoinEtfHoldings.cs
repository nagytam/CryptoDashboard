using CryptoDashboard.Domain.Etf;

namespace CryptoDashboard.Application.Etf;

/// <summary>Port: the daily holdings snapshots (shares outstanding and bitcoin held) of the spot Bitcoin ETFs that publish them, oldest first.</summary>
public interface ISpotBitcoinEtfHoldings
{
    IReadOnlyList<SpotBitcoinEtfHolding> History { get; }
}
