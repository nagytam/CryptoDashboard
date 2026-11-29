using System.Globalization;
using CryptoDashboard.Application.Localization;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class MessagesTests
{
    private CultureInfo _previous = null!;

    [TestInitialize]
    public void Save() => _previous = CultureInfo.CurrentUICulture;

    [TestCleanup]
    public void Restore() => CultureInfo.CurrentUICulture = _previous;

    [TestMethod]
    public void T_TranslatesIntoTheCurrentUiCulture()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("de");

        Assert.AreEqual(
            "Das Modell hat eine leere Antwort geliefert.",
            Messages.T("The model returned an empty answer."));
    }

    [TestMethod]
    public void T_WithoutATranslation_ReturnsTheEnglishText()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("fr");

        Assert.AreEqual("A message that has no translation", Messages.T("A message that has no translation"));
    }

    [TestMethod]
    public void F_FillsThePlaceholdersInTheCurrentLanguage()
    {
        CultureInfo.CurrentUICulture = new CultureInfo("hu");

        Assert.AreEqual(
            "Az asszisztens 4 eszközhívási kör után válasz nélkül leállt. Próbáljon szűkebb kérdést feltenni.",
            Messages.F("The assistant stopped after {0} rounds of tool calls without an answer. Try a narrower question.", 4));
    }
}
