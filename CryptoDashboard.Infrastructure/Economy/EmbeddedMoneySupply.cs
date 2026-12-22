using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The money supply file embedded into this assembly at build time. The file is produced by the CryptoUpdater
/// console app.
/// </summary>
public sealed class EmbeddedMoneySupply : IMoneySupplyHistory
{
    /// <summary>The embedded resource name, as set in the project file.</summary>
    public const string FileName = "USDM2.txt.gz";

    private readonly Lazy<MoneySupplyHistory?> _usdM2;

    public EmbeddedMoneySupply()
    {
        _usdM2 = new Lazy<MoneySupplyHistory?>(() => Load());
    }

    public MoneySupplyHistory? UsdM2 => _usdM2.Value;

    private static MoneySupplyHistory? Load()
    {
        using var reader = DataFeedStore.OpenText(FileName);
        if (reader is null)
        {
            return null;
        }
        // FRED series M2SL: M2 money stock, seasonally adjusted, monthly.
        return new MoneySupplyHistory("M2SL", "US M2 money stock", "billions of USD", MoneySupplyCsv.ReadPoints(reader));
    }
}
