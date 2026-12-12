using System.Text.RegularExpressions;
using ArchUnitNet;

namespace CryptoDashboard.Architecture.Tests;

/// <summary>
/// Checks the imports of one project against a rule. ArchUnitNET reads the imports of the project's C# files, and the
/// imports of its Razor components (@using lines) are read here, because ArchUnitNET does not read .razor files.
/// </summary>
internal static partial class ArchitectureRules
{
    private static readonly SemaphoreSlim WorkingDirectoryLock = new(1, 1);

    /// <summary>Returns one message per import that breaks the rule. An empty list means the project passes.</summary>
    public static async Task<IReadOnlyList<string>> CheckAsync(string projectName, Func<string, bool> allowedImport)
    {
        var messages = new List<string>();

        // ArchUnitNET resolves the project path against the working directory, so it is switched for the check.
        await WorkingDirectoryLock.WaitAsync();
        var previous = Directory.GetCurrentDirectory();
        try
        {
            Directory.SetCurrentDirectory(RepositoryLayout.Root);
            var violations = await ArchUnit.ProjectFiles(RepositoryLayout.ProjectFile(projectName))
                .InPath("**")
                .Should()
                .AdhereTo(edge => allowedImport(edge.Target))
                .CheckAsync();

            messages.AddRange(violations.Select(violation => violation.ToString() ?? string.Empty));
        }
        finally
        {
            Directory.SetCurrentDirectory(previous);
            WorkingDirectoryLock.Release();
        }

        foreach (var (file, import) in RazorImports(projectName))
        {
            if (!allowedImport(import))
            {
                messages.Add($"{file} imports {import} (@using)");
            }
        }

        return messages;
    }

    /// <summary>True for an import of the .NET base class libraries.</summary>
    public static bool IsSystem(string import) => InNamespace(import, "System");

    /// <summary>True when the import is the namespace or a namespace below it.</summary>
    public static bool InNamespace(string import, string ns) =>
        import == ns || import.StartsWith(ns + ".", StringComparison.Ordinal);

    public static bool InAnyNamespace(string import, IEnumerable<string> namespaces) =>
        namespaces.Any(ns => InNamespace(import, ns));

    private static IEnumerable<(string File, string Import)> RazorImports(string projectName)
    {
        var projectDirectory = Path.Combine(RepositoryLayout.Root, projectName);
        var razorFiles = Directory.EnumerateFiles(projectDirectory, "*.razor", SearchOption.AllDirectories)
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"));

        foreach (var file in razorFiles)
        {
            foreach (Match match in RazorUsing().Matches(File.ReadAllText(file)))
            {
                yield return (Path.GetRelativePath(RepositoryLayout.Root, file), match.Groups["namespace"].Value);
            }
        }
    }

    [GeneratedRegex(@"^\s*@using\s+(?:static\s+)?(?<namespace>[A-Za-z_][\w.]*)", RegexOptions.Multiline)]
    private static partial Regex RazorUsing();
}
