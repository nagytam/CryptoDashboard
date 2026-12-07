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

    [TestMethod]
    public void EveryTextInTheCode_IsInTheEnglishFileAndEveryTranslation()
    {
        // The texts are the literal arguments of T("...") and F("...") in the Presentation sources. Each one must be
        // a key of the English file and have a translation in every language, so that no page shows untranslated text.
        var texts = TextsUsedInTheSources();
        Assert.IsTrue(texts.Count > 100, $"Only {texts.Count} texts were found; the source folder may not have been located.");

        var english = new HashSet<string>(English());
        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            texts.Where(text => !english.Contains(text)).OrderBy(text => text, StringComparer.Ordinal).ToList(),
            "Texts used in the code that are missing from Strings.resx");

        foreach (var language in Languages.All.Where(language => language.Code != Languages.Default))
        {
            var translated = TranslationsOf(language.Code);
            var missing = texts.Where(text => translated.GetString(text) is null).OrderBy(text => text, StringComparer.Ordinal).ToList();
            CollectionAssert.AreEqual(Array.Empty<string>(), missing, $"{language.Code} misses texts used in the code");
        }
    }

    /// <summary>The literal texts passed to T(...) and F(...) in the Presentation project's .razor and .cs files.</summary>
    private static HashSet<string> TextsUsedInTheSources()
    {
        var presentation = Path.Combine(FindRepositoryRoot(), "CryptoDashboard.Presentation");
        var call = new Regex(@"(?<![\w.])[TF]\(\s*""([^""\\]*)""");
        var separator = Path.DirectorySeparatorChar;

        var texts = new HashSet<string>();
        foreach (var file in Directory.EnumerateFiles(presentation, "*.*", SearchOption.AllDirectories)
                     .Where(path => path.EndsWith(".razor", StringComparison.Ordinal) || path.EndsWith(".cs", StringComparison.Ordinal))
                     .Where(path => !path.Contains($"{separator}obj{separator}") && !path.Contains($"{separator}bin{separator}")))
        {
            foreach (Match match in call.Matches(File.ReadAllText(file)))
            {
                texts.Add(match.Groups[1].Value);
            }
        }

        return texts;
    }

    /// <summary>Walks up from the test output folder to the folder that holds the solution.</summary>
    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CryptoDashboard.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The solution folder was not found above the test output folder.");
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
