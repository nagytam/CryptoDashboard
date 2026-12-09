using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class FeatureFlagsTests
{
    [TestMethod]
    public void CreditCardPage_IsHiddenByDefault()
    {
        Assert.IsFalse(new FeatureFlags().CreditCardPage);
    }
}
