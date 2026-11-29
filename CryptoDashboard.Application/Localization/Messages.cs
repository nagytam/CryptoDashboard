using System.Globalization;
using System.Resources;

namespace CryptoDashboard.Application.Localization;

/// <summary>
/// Looks up the user-visible messages of the application and infrastructure layers in <c>Resources/Messages.resx</c>.
/// The English text is the key, so a message that has no translation shows in English.
/// The language is the current UI culture, which the presentation layer sets to the language the visitor chose.
/// </summary>
public static class Messages
{
    private static readonly ResourceManager Resources =
        new("CryptoDashboard.Application.Resources.Messages", typeof(Messages).Assembly);

    /// <summary>The translation of an English message in the current UI culture, or the message itself.</summary>
    public static string T(string message) =>
        Resources.GetString(message, CultureInfo.CurrentUICulture) ?? message;

    /// <summary>The translation of an English message with its <c>{0}</c>, <c>{1}</c>, ... placeholders filled in.</summary>
    public static string F(string message, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentUICulture, T(message), arguments);
}
