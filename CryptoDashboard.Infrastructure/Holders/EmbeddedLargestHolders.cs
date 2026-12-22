using CryptoDashboard.Application.Holders;
using CryptoDashboard.Domain.Holders;
using CryptoDashboard.Infrastructure.Common;

namespace CryptoDashboard.Infrastructure.Holders;

/// <summary>
/// The largest holder file embedded into this assembly at build time. CryptoUpdater writes it to the "holders" folder as
/// <c>LargestHolders.txt.gz</c>. When the file is missing, there are no holders.
/// </summary>
public sealed class EmbeddedLargestHolders : ILargestHolders
{
    /// <summary>The embedded resource name of the file, as set in the project file.</summary>
    public const string Resource = "holders/LargestHolders.txt.gz";

    private readonly Lazy<IReadOnlyList<LargestHolder>> _holders;

    public EmbeddedLargestHolders()
    {
        _holders = new Lazy<IReadOnlyList<LargestHolder>>(() => Load());
    }

    public IReadOnlyList<LargestHolder> Holders => _holders.Value;

    private static IReadOnlyList<LargestHolder> Load()
    {
        using var reader = DataFeedStore.OpenText(Resource);
        if (reader is null)
        {
            return [];
        }
        return LargestHolderCsv.ReadRows(reader);
    }
}
