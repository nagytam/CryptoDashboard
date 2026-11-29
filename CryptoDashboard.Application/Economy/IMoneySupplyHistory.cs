using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Application.Economy;

/// <summary>Port: where the money supply history comes from. The infrastructure layer decides how it is stored.</summary>
public interface IMoneySupplyHistory
{
    /// <summary>The US M2 money stock, or null when no data is available.</summary>
    MoneySupplyHistory? UsdM2 { get; }
}
