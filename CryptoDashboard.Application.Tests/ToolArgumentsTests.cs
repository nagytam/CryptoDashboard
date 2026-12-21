using CryptoDashboard.Application.Assistant;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Application.Tests;

[TestClass]
public class ToolArgumentsTests
{
    [TestMethod]
    [DataRow("")]
    [DataRow("not json")]
    [DataRow("[1, 2]")]
    public void Parse_YieldsNoArguments_ForTextThatIsNotAJsonObject(string json)
    {
        Assert.IsEmpty(ToolArguments.Parse(json));
    }

    [TestMethod]
    public void Parse_IsCaseInsensitiveAboutNames()
    {
        var arguments = ToolArguments.Parse("{\"Symbol\":\"BTC\"}");

        Assert.AreEqual("BTC", ToolArguments.GetString(arguments, "symbol"));
    }

    [TestMethod]
    public void GetInt_AcceptsNumbersAndNumericText()
    {
        Assert.AreEqual(7, ToolArguments.GetInt(ToolArguments.Parse("{\"days\":7}"), "days"));
        Assert.AreEqual(7, ToolArguments.GetInt(ToolArguments.Parse("{\"days\":\"7\"}"), "days"));
        Assert.IsNull(ToolArguments.GetInt(ToolArguments.Parse("{\"days\":\"seven\"}"), "days"));
        Assert.IsNull(ToolArguments.GetInt(ToolArguments.Parse("{}"), "days"));
    }

    [TestMethod]
    public void GetString_IsNullWhenTheValueIsNotText()
    {
        Assert.IsNull(ToolArguments.GetString(ToolArguments.Parse("{\"symbol\":5}"), "symbol"));
    }
}
