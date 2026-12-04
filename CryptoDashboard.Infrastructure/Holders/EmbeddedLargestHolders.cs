using System.IO.Compression;
using System.Reflection;
using CryptoDashboard.Application.Holders;
using CryptoDashboard.Domain.Holders;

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
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the file.</param>
    public EmbeddedLargestHolders(Assembly resources)
    {
        _holders = new Lazy<IReadOnlyList<LargestHolder>>(() => Load(resources));
    }

    public IReadOnlyList<LargestHolder> Holders => _holders.Value;

    private static IReadOnlyList<LargestHolder> Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(Resource);
        if (stream is null)
        {
            return [];
        }

        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        return LargestHolderCsv.ReadRows(reader);
    }
}
