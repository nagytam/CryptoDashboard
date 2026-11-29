using System.Globalization;

namespace CryptoDashboard.Localization;

/// <summary>A language the user interface is translated into. The name is written in that language.</summary>
public sealed record Language(string Code, string Name);

/// <summary>The supported languages. English is the default, and the language used when none is chosen.</summary>
public static class Languages
{
    public const string Default = "en";

    public static readonly IReadOnlyList<Language> All =
    [
        new("en", "English"),
        new("de", "Deutsch"),
        new("fr", "Français"),
        new("it", "Italiano"),
        new("es", "Español"),
        new("hu", "Magyar"),
    ];

    /// <summary>The supported language code for the given code, or the default when it is not supported.</summary>
    public static string Normalize(string? code) =>
        All.FirstOrDefault(language => string.Equals(language.Code, code, StringComparison.OrdinalIgnoreCase))?.Code
        ?? Default;

    /// <summary>
    /// The first browser language whose main part is supported ("de-AT" gives "de"), in the browser's order of
    /// preference. The default when none is supported.
    /// </summary>
    public static string FromBrowserLanguages(IEnumerable<string?> browserLanguages)
    {
        foreach (var tag in browserLanguages)
        {
            var main = (tag ?? string.Empty).Split('-', '_')[0];
            var code = Normalize(main);
            if (string.Equals(code, main, StringComparison.OrdinalIgnoreCase))
            {
                return code;
            }
        }

        return Default;
    }

    /// <summary>
    /// Makes the given language the UI culture of this app, so every <see cref="Loc"/> lookup and every
    /// resource of the application uses it. Only the UI culture changes: number and date formats stay as they are,
    /// because the price inputs are parsed with the current culture.
    /// </summary>
    public static void Apply(string code)
    {
        var culture = new CultureInfo(Normalize(code));
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
