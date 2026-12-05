using CryptoDashboard.Domain.Supply;

namespace CryptoDashboard.Application.Supply;

/// <summary>Port: the daily supply figures of each coin, oldest first. The infrastructure layer decides where they come from.</summary>
public interface ICoinSupply
{
    IReadOnlyList<CoinSupplyDay> History { get; }
}
