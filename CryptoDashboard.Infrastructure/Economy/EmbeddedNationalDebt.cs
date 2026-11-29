using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;

namespace CryptoDashboard.Infrastructure.Economy;

/// <summary>
/// The national debt file embedded into this assembly at build time. The file is produced by the CryptoUpdater
/// console app.
/// </summary>
public sealed class EmbeddedNationalDebt : INationalDebtHistory
{
    /// <summary>The embedded resource name, as set in the project file.</summary>
    public const string FileName = "USDDebt.txt.gz";

    private readonly Lazy<NationalDebtHistory?> _usTotalDebt;

    public EmbeddedNationalDebt()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the national debt file.</param>
    public EmbeddedNationalDebt(Assembly resources)
    {
        _usTotalDebt = new Lazy<NationalDebtHistory?>(() => Load(resources));
    }

    public NationalDebtHistory? UsTotalDebt => _usTotalDebt.Value;

    private static NationalDebtHistory? Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(FileName);
        if (stream is null)
        {
            return null;
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        // FRED series GFDEBTN: Federal debt, total public debt, quarterly.
        return new NationalDebtHistory("GFDEBTN", "US total public debt", "millions of USD", NationalDebtCsv.ReadPoints(reader));
    }
}
