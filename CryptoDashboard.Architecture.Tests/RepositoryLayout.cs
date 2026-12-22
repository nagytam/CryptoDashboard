namespace CryptoDashboard.Architecture.Tests;

/// <summary>
/// Where the projects live and which namespaces each layer owns. The rules in the test classes are written against
/// these names, so a new namespace in a layer has to be added here.
/// </summary>
internal static class RepositoryLayout
{
    public const string DomainLayer = "CryptoDashboard.Domain";
    public const string ApplicationLayer = "CryptoDashboard.Application";
    public const string InfrastructureLayer = "CryptoDashboard.Infrastructure";
    public const string PresentationLayer = "CryptoDashboard.Presentation";
    public const string HostLayer = "CryptoDashboard";
    public const string UpdaterLayer = "CryptoUpdater";
    public const string DataFeedsLayer = "CryptoDashboard.DataFeeds";

    /// <summary>The namespaces the Presentation project declares. The host root namespace is shared by the host and
    /// the Presentation project, so it is not used to tell them apart.</summary>
    public static readonly string[] PresentationNamespaces =
    [
        "CryptoDashboard.Presentation",
        "CryptoDashboard.Charts",
        "CryptoDashboard.Components",
        "CryptoDashboard.Layout",
        "CryptoDashboard.Localization",
        "CryptoDashboard.Maps",
        "CryptoDashboard.Services",
    ];

    /// <summary>Namespaces only the WebAssembly host declares.</summary>
    public static readonly string[] HostNamespaces =
    [
        "CryptoDashboard.Configuration",
    ];

    /// <summary>The solution file marks the repository root.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The project file of a project, relative to the repository root. ArchUnitNET resolves paths against the
    /// working directory and does not accept absolute paths, so callers switch to <see cref="Root"/> first.</summary>
    public static string ProjectFile(string projectName) => Path.Combine(projectName, projectName + ".csproj");

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CryptoDashboard.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The repository root (the folder with CryptoDashboard.slnx) was not found.");
    }
}
