using CryptoDashboard.Application.Institutions;
using CryptoDashboard.Domain.Institutions;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Institutions;

/// <summary>The institutional holdings file, from the datafeed database. A missing file means no holdings.</summary>
public sealed class EmbeddedInstitutionalHolders : IInstitutionalHolders
{
    /// <summary>The name of the file in the datafeed database.</summary>
    public const string Resource = "institutions/InstitutionalHolders.txt";

    private readonly Lazy<IReadOnlyList<InstitutionalHolder>> _holders;

    public EmbeddedInstitutionalHolders()
    {
        _holders = new Lazy<IReadOnlyList<InstitutionalHolder>>(() => Load());
    }

    public IReadOnlyList<InstitutionalHolder> Holders => _holders.Value;

    private static IReadOnlyList<InstitutionalHolder> Load()
    {
        using var reader = DataFeedStore.OpenText(Resource);
        if (reader is null)
        {
            return [];
        }

        return InstitutionalHolderCsv.ReadRows(reader)
            .OrderBy(holder => holder.Coin, StringComparer.Ordinal)
            .ThenByDescending(holder => holder.Amount)
            .ToList();
    }
}
