using CryptoDashboard.Application.Economy;
using CryptoDashboard.Domain.Economy;
using CryptoDashboard.Infrastructure.Common;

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
    {
        _usTotalDebt = new Lazy<NationalDebtHistory?>(() => Load());
    }

    public NationalDebtHistory? UsTotalDebt => _usTotalDebt.Value;

    private static NationalDebtHistory? Load()
    {
        using var reader = DataFeedStore.OpenText(FileName);
        if (reader is null)
        {
            return null;
        }
        // FRED series GFDEBTN: Federal debt, total public debt, quarterly.
        return new NationalDebtHistory("GFDEBTN", "US total public debt", "millions of USD", NationalDebtCsv.ReadPoints(reader));
    }
}
