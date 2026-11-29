using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;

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
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the money supply file.</param>
    public EmbeddedMoneySupply(Assembly resources)
    {
        _usdM2 = new Lazy<MoneySupplyHistory?>(() => Load(resources));
    }

    public MoneySupplyHistory? UsdM2 => _usdM2.Value;

    private static MoneySupplyHistory? Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(FileName);
        if (stream is null)
        {
            return null;
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        // FRED series M2SL: M2 money stock, seasonally adjusted, monthly.
        return new MoneySupplyHistory("M2SL", "US M2 money stock", "billions of USD", MoneySupplyCsv.ReadPoints(reader));
    }
}
