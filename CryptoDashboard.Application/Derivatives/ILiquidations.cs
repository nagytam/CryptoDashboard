using CryptoDashboard.Domain.Derivatives;

namespace CryptoDashboard.Application.Derivatives;

/// <summary>Port: the hourly liquidations of each perpetual-futures market, by price band, oldest first.</summary>
public interface ILiquidations
{
    IReadOnlyList<LiquidationBucket> History { get; }
}
