using System.Globalization;

namespace CryptoUpdater;

/// <summary>The command-line options: --output and --start.</summary>
internal sealed record UpdaterOptions(string OutputDirectory, DateOnly StartDate)
{
    /// <summary>Parses the arguments. Returns false and an error message when an argument is unknown or incomplete.</summary>
    public static bool TryParse(string[] args, out UpdaterOptions options, out string? error)
    {
        var outputDir = "CryptoDashboard.Infrastructure/Data";
        var startDate = new DateOnly(2020, 1, 1);

        var i = 0;
        while (i < args.Length)
        {
            switch (args[i])
            {
                case "--output" when i + 1 < args.Length:
                    outputDir = args[i + 1];
                    i += 2;
                    break;
                case "--start" when i + 1 < args.Length:
                    startDate = DateOnly.ParseExact(args[i + 1], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    i += 2;
                    break;
                default:
                    options = null!;
                    error = $"Unknown or incomplete argument: {args[i]}";
                    return false;
            }
        }

        options = new UpdaterOptions(outputDir, startDate);
        error = null;
        return true;
    }
}
