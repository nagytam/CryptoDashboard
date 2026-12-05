using System.Reflection;
using CryptoDashboard.Application.Security;
using CryptoDashboard.Domain.Security;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Security;

/// <summary>
/// The hacks file embedded into this assembly: <c>security/Hacks.txt.gz</c>, written by CryptoUpdater from DefiLlama's list.
/// Rows are "Date;Name;Classification;Technique;AmountUsd;Chains;ReturnedUsd", with the chains separated by commas.
/// </summary>
public sealed class EmbeddedSecurityIncidents : ISecurityIncidents
{
    private const string ResourceName = "security/Hacks.txt.gz";
    private const int Columns = 7;

    private readonly Lazy<IReadOnlyList<SecurityIncident>> _all;

    public EmbeddedSecurityIncidents()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the hacks file.</param>
    public EmbeddedSecurityIncidents(Assembly resources)
    {
        _all = new Lazy<IReadOnlyList<SecurityIncident>>(() => Load(resources));
    }

    public IReadOnlyList<SecurityIncident> All => _all.Value;

    private static IReadOnlyList<SecurityIncident> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(cells => (Date: EmbeddedTable.Date(cells[0]), Cells: cells))
            .Where(row => row.Date is not null && row.Cells[1].Length > 0)
            .Select(row => new SecurityIncident(
                row.Date!.Value,
                row.Cells[1],
                row.Cells[2],
                row.Cells[3],
                EmbeddedTable.Number(row.Cells[4]),
                row.Cells[5].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                EmbeddedTable.Number(row.Cells[6])))
            .OrderByDescending(incident => incident.Date)
            .ThenBy(incident => incident.Name, StringComparer.Ordinal)
            .ToList();
}
