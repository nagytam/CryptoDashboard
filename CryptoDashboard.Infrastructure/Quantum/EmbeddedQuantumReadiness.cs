using System.Reflection;
using CryptoDashboard.Application.Quantum;
using CryptoDashboard.Domain.Quantum;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Quantum;

/// <summary>
/// The quantum readiness feed embedded into this assembly: <c>quantum/QuantumReadiness.txt.gz</c>, written by CryptoUpdater,
/// one row per coin. Rows have 12 cells, see <see cref="Columns"/>. The lists of problems, solutions and sources are
/// separated by " | " in their cell.
/// </summary>
public sealed class EmbeddedQuantumReadiness : IQuantumReadiness
{
    private const string ResourceName = "quantum/QuantumReadiness.txt.gz";
    private const int Columns = 12;
    private const string ListSeparator = " | ";

    private readonly Lazy<IReadOnlyList<CoinQuantumReadiness>> _coins;

    public EmbeddedQuantumReadiness()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the feed.</param>
    public EmbeddedQuantumReadiness(Assembly resources)
    {
        _coins = new Lazy<IReadOnlyList<CoinQuantumReadiness>>(() => Load(resources));
    }

    public IReadOnlyList<CoinQuantumReadiness> Coins => _coins.Value;

    private static IReadOnlyList<CoinQuantumReadiness> Load(Assembly assembly) =>
        EmbeddedTable.Rows(assembly, ResourceName, Columns)
            .Select(Row)
            .Where(row => row is not null)
            .Select(row => row!)
            .OrderBy(row => row.Symbol, StringComparer.Ordinal)
            .ToList();

    // The cells are: Date;ReviewedOn;Symbol;Name;Stage;Signatures;Problems;Solutions;Timeline;Sources;MarketCapUsd;MarketCapRank.
    // A row without a date, a symbol or a known stage is skipped.
    private static CoinQuantumReadiness? Row(string[] cells)
    {
        var date = EmbeddedTable.Date(cells[0]);
        var reviewed = EmbeddedTable.Date(cells[1]);
        if (date is null || reviewed is null || cells[2].Length == 0 || !Enum.TryParse<QuantumStage>(cells[4], out var stage))
        {
            return null;
        }

        return new CoinQuantumReadiness(
            date.Value,
            reviewed.Value,
            cells[2],
            cells[3],
            stage,
            cells[5],
            List(cells[6]),
            List(cells[7]),
            cells[8],
            List(cells[9]),
            EmbeddedTable.Number(cells[10]),
            int.TryParse(cells[11], out var rank) ? rank : null);
    }

    private static IReadOnlyList<string> List(string cell) =>
        cell.Split(ListSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
