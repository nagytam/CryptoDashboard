using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace CryptoDashboard.Application.Localization;

/// <summary>
/// Reads the translations of one resource file from the assembly that contains them. The translations are embedded
/// in the assembly, not shipped as satellite assemblies: a WebAssembly client downloads only the satellite assembly of
/// the browser's language at startup, so a language the visitor chooses later could not be shown with
/// <see cref="ResourceManager"/>. Each language is read once, on first use.
/// </summary>
/// <param name="assembly">The assembly the resource file is embedded in.</param>
/// <param name="baseName">The resource name without the language, e.g. <c>CryptoDashboard.Resources.Messages</c>.</param>
public sealed class EmbeddedTranslations(Assembly assembly, string baseName)
{
    private readonly ConcurrentDictionary<string, ResourceSet?> _sets = new(StringComparer.Ordinal);

    /// <summary>
    /// The translation of the English text in the language of the culture, or the English file's text when the
    /// language has no translation of it, or null when neither has it. The language is the main part of the
    /// culture ("de-AT" gives "de").
    /// </summary>
    public string? Find(string text, CultureInfo culture) =>
        Set(culture.TwoLetterISOLanguageName)?.GetString(text) ?? Set(string.Empty)?.GetString(text);

    // The default (English) file has no language in its name; the others have the language code before "resources".
    private ResourceSet? Set(string language) => _sets.GetOrAdd(language, Load);

    private ResourceSet? Load(string language)
    {
        var name = language.Length == 0 ? $"{baseName}.resources" : $"{baseName}.{language}.resources";
        using var stream = assembly.GetManifestResourceStream(name);
        return stream is null ? null : new ResourceSet(stream);
    }
}
