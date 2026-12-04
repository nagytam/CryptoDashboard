using System.Reflection;
using CryptoDashboard.Application.Institutions;
using CryptoDashboard.Domain.Institutions;

namespace CryptoDashboard.Infrastructure.Institutions;

/// <summary>The institutional holdings file embedded into this assembly at build time. Missing file means no holdings.</summary>
public sealed class EmbeddedInstitutionalHolders : IInstitutionalHolders
{
    /// <summary>The embedded resource name of the file, as set in the project file.</summary>
    public const string Resource = "institutions/InstitutionalHolders.txt";

    private readonly Lazy<IReadOnlyList<InstitutionalHolder>> _holders;

    public EmbeddedInstitutionalHolders()
        : this(Assembly.GetExecutingAssembly())
    {
    }

    /// <param name="resources">The assembly whose manifest resources hold the file.</param>
    public EmbeddedInstitutionalHolders(Assembly resources)
    {
        _holders = new Lazy<IReadOnlyList<InstitutionalHolder>>(() => Load(resources));
    }

    public IReadOnlyList<InstitutionalHolder> Holders => _holders.Value;

    private static IReadOnlyList<InstitutionalHolder> Load(Assembly assembly)
    {
        using var stream = assembly.GetManifestResourceStream(Resource);
        if (stream is null)
        {
            return [];
        }

        using var reader = new StreamReader(stream);
        return InstitutionalHolderCsv.ReadRows(reader)
            .OrderBy(holder => holder.Coin, StringComparer.Ordinal)
            .ThenByDescending(holder => holder.Amount)
            .ToList();
    }
}
