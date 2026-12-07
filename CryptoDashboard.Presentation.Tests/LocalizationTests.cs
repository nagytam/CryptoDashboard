using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using CryptoDashboard.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class LocalizationTests
{
    private CultureInfo _previous = null!;
    private CultureInfo? _previousDefault;

    [TestInitialize]
    public void Save()
    {
        _previous = CultureInfo.CurrentUICulture;
        _previousDefault = CultureInfo.DefaultThreadCurrentUICulture;
    }

    [TestCleanup]
    public void Restore()
    {
        CultureInfo.CurrentUICulture = _previous;
        CultureInfo.DefaultThreadCurrentUICulture = _previousDefault;
    }

    [TestMethod]
    public void Languages_UnsupportedOrMissingCodes_FallBackToEnglish()
    {
        Assert.AreEqual("en", Languages.Normalize(null));
        Assert.AreEqual("en", Languages.Normalize("xx"));
        Assert.AreEqual("de", Languages.Normalize("DE"));
    }

    [TestMethod]
    public void Languages_TheSupportedLanguagesAreTheSixRequested()
    {
        CollectionAssert.AreEqual(
            new[] { "en", "de", "fr", "it", "es", "hu" },
            Languages.All.Select(language => language.Code).ToArray());
    }

    [TestMethod]
    public void FromBrowserLanguages_UsesTheFirstSupportedMainLanguage()
    {
        Assert.AreEqual("de", Languages.FromBrowserLanguages(["de-AT", "en"]));
        Assert.AreEqual("hu", Languages.FromBrowserLanguages(["xx", "hu_HU"]));
        Assert.AreEqual("fr", Languages.FromBrowserLanguages(["fr"]));
    }

    [TestMethod]
    public void FromBrowserLanguages_FallsBackToEnglishWhenNoneIsSupported()
    {
        Assert.AreEqual("en", Languages.FromBrowserLanguages(["ja-JP", ""]));
        Assert.AreEqual("en", Languages.FromBrowserLanguages([]));
    }

    [TestMethod]
    public void Loc_TranslatesIntoTheCurrentUiCulture()
    {
        Languages.Apply("de");
        Assert.AreEqual("Kryptowährungen", Loc.T("Coins"));

        Languages.Apply("hu");
        Assert.AreEqual("Kriptovaluták", Loc.T("Coins"));
    }

    [TestMethod]
    public void Loc_TextWithoutATranslation_IsShownAsWritten()
    {
        Languages.Apply("fr");
        Assert.AreEqual("A text that has no translation", Loc.T("A text that has no translation"));
    }

    [TestMethod]
    public void Loc_TranslatesWhenTheLanguageChangesAtRunTime()
    {
        // The web client changes the language while it runs, after the English texts were already looked up.
        Languages.Apply("en");
        Assert.AreEqual("Menu", Loc.T("Menu"));

        Languages.Apply("de");
        Assert.AreEqual("Menü", Loc.T("Menu"));
    }

    [TestMethod]
    public void Loc_Format_FillsThePlaceholdersInTheCurrentLanguage()
    {
        Languages.Apply("de");
        Assert.AreEqual("Seite 2 von 5", Loc.F("Page {0} of {1}", 2, 5));

        Languages.Apply("en");
        Assert.AreEqual("Page 2 of 5", Loc.F("Page {0} of {1}", 2, 5));
    }

    [TestMethod]
    public void EveryLanguage_TranslatesEveryText()
    {
        foreach (var language in Languages.All.Where(language => language.Code != Languages.Default))
        {
            var translated = TranslationsOf(language.Code);
            Assert.IsNotNull(translated, language.Code);

            var missing = English().Where(key => translated.GetString(key) is null).ToList();
            CollectionAssert.AreEqual(Array.Empty<string>(), missing, $"{language.Code} misses texts");
        }
    }

    [TestMethod]
    public void EveryTranslation_KeepsThePlaceholdersOfTheEnglishText()
    {
        var placeholder = new Regex(@"\{\d+\}");
        foreach (var language in Languages.All.Where(language => language.Code != Languages.Default))
        {
            var translated = TranslationsOf(language.Code)!;
            foreach (var key in English())
            {
                var expected = placeholder.Matches(key).Select(match => match.Value).OrderBy(value => value).ToArray();
                var actual = placeholder.Matches(translated.GetString(key)!).Select(match => match.Value).OrderBy(value => value).ToArray();
                CollectionAssert.AreEqual(expected, actual, $"{language.Code}: {key}");
            }
        }
    }

    /// <summary>A <c>T("...")</c> or <c>F("...", ...)</c> call; group 1 is the English text, still in C# escapes.</summary>
    private static readonly Regex UiTextCall = new(@"(?<!\w)[TF]\(\s*""((?:[^""\\]|\\.)*)""");

    [TestMethod]
    public void EveryTextInTheUi_HasAnEntryInEveryLanguage()
    {
        var sets = Languages.All.Select(language => (language.Code, Set: TranslationsOf(language.Code == Languages.Default ? "" : language.Code))).ToList();
        var missing = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var file in UiSourceFiles())
        {
            // Skip comment lines, which may quote the calls as examples.
            var code = string.Join('\n', File.ReadLines(file).Where(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal)));
            foreach (Match call in UiTextCall.Matches(code))
            {
                var text = call.Groups[1].Value.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\\\", "\\", StringComparison.Ordinal);
                foreach (var (language, set) in sets)
                {
                    if (set.GetString(text) is null) missing.Add($"{language}: {Path.GetFileName(file)} \"{text}\"");
                }
            }
        }
        CollectionAssert.AreEqual(Array.Empty<string>(), missing.ToList(),
            "Texts shown through T or F have no entry in every Resources/Strings*.resx file, so they would show in English");
    }

    /// <summary>The Razor and C# sources of the presentation project, found from this test file's location.</summary>
    private static IEnumerable<string> UiSourceFiles([System.Runtime.CompilerServices.CallerFilePath] string thisFile = "")
    {
        var presentation = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "CryptoDashboard.Presentation"));
        return Directory.EnumerateFiles(presentation, "*.*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".razor", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"));
    }

    /// <summary>The translations of one language as embedded in the assembly; the empty code is the English file.</summary>
    private static ResourceSet TranslationsOf(string code)
    {
        var name = code.Length == 0 ? "CryptoDashboard.Resources.Strings.resources" : $"CryptoDashboard.Resources.Strings.{code}.resources";
        using var stream = typeof(Loc).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"{name} is not embedded in the assembly.");
        return new ResourceSet(stream);
    }

    /// <summary>The English texts, which are the keys of every translation.</summary>
    private static IEnumerable<string> English()
    {
        var english = TranslationsOf("");
        foreach (System.Collections.DictionaryEntry entry in english)
        {
            yield return entry.Key.ToString()!;
        }
    }
}
