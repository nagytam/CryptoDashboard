using System.Reflection;

namespace CryptoDashboard.Services;

/// <summary>The application version, taken from the <c>Version</c> property of CryptoDashboard.csproj.</summary>
public static class AppInfo
{
    public static string Version { get; } = ReadVersion();

    private static string ReadVersion()
    {
        var informational = typeof(AppInfo).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        // Drop the source revision suffix ("+abc123") that the build can append.
        return informational is null ? "dev" : informational.Split('+')[0];
    }
}
