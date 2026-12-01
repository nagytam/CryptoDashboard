using CryptoDashboard.Domain.Regulation;
using CryptoDashboard.Infrastructure.Regulation;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Infrastructure.Tests;

[TestClass]
public class CryptoRegulationSurveyTests
{
    private static RegulationSurvey Survey =>
        new EmbeddedCryptoRegulationSurvey().For(RegulationSources.Survey.Name)
        ?? throw new InvalidOperationException("The regulation survey is not embedded.");

    [TestMethod]
    public void Survey_IsReturnedForItsOwnSourceOnly()
    {
        var survey = new EmbeddedCryptoRegulationSurvey();

        Assert.IsNotNull(survey.For("Crypto regulation survey"));
        Assert.IsNull(survey.For("FRED"));
    }

    [TestMethod]
    public void Survey_HasAnAsOfDate()
    {
        Assert.AreNotEqual(default, Survey.AsOf);
    }

    [TestMethod]
    public void Survey_HasOneEntryPerCountryCode()
    {
        var codes = Survey.Countries.Select(c => c.Code).ToArray();

        Assert.AreEqual(codes.Length, codes.Distinct(StringComparer.Ordinal).Count());
        Assert.IsTrue(codes.All(code => code.Length == 3 && code.All(char.IsAsciiLetterUpper)));
    }

    [TestMethod]
    public void Survey_EveryCountryHasAName_AndAHint()
    {
        foreach (var country in Survey.Countries)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(country.Name), country.Code);
            Assert.IsFalse(string.IsNullOrWhiteSpace(country.Hint), country.Code);
        }
    }

    [TestMethod]
    public void Survey_CoversEveryStatus()
    {
        foreach (var status in Enum.GetValues<RegulationStatus>())
        {
            Assert.IsTrue(Survey.Countries.Any(c => c.Status == status), status.ToString());
        }
    }

    [TestMethod]
    public void Survey_ClassifiesKnownCountries()
    {
        var byCode = Survey.Countries.ToDictionary(c => c.Code);

        Assert.AreEqual(RegulationStatus.Prohibited, byCode["CHN"].Status);
        Assert.AreEqual(RegulationStatus.Regulated, byCode["CHE"].Status);
        Assert.AreEqual(RegulationStatus.Regulated, byCode["USA"].Status);
    }
}
