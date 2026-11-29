using System.Globalization;
using System.Resources;

namespace CryptoDashboard.Localization;

/// <summary>
/// Looks up the user-visible text of the UI in <c>Resources/Strings.resx</c> and its translations.
/// The English text is the key, so a text without a translation shows in English. The language is the
/// current UI culture, which <see cref="Languages.Apply"/> sets to the language the visitor chose.
/// Razor pages use it through <c>@T("...")</c> and, for text with values, <c>@F("... {0} ...", value)</c>.
/// </summary>
public static class Loc
{
    private static readonly ResourceManager Resources =
        new("CryptoDashboard.Resources.Strings", typeof(Loc).Assembly);

    /// <summary>The translation of an English text in the current UI culture, or the text itself.</summary>
    public static string T(string text) =>
        Resources.GetString(text, CultureInfo.CurrentUICulture) ?? text;

    /// <summary>The translation of an English text with its <c>{0}</c>, <c>{1}</c>, ... placeholders filled in.</summary>
    public static string F(string text, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentUICulture, T(text), arguments);
}
