using System.Text.Json;
using CryptoDashboard.Application.Assistant;
using CryptoDashboard.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Presentation.Tests;

[TestClass]
public class AiToolBridgeSchemaTests
{
    [TestMethod]
    public void Schema_DescribesEachParameterWithItsJsonType()
    {
        var schema = JsonDocument.Parse(AiToolBridge.Schema(
        [
            new AiToolParameter("symbol", "string", "Coin symbol."),
            new AiToolParameter("limit", "integer", "Rows to return.", Required: false),
        ])).RootElement;

        Assert.AreEqual("object", schema.GetProperty("type").GetString());
        Assert.AreEqual("string", schema.GetProperty("properties").GetProperty("symbol").GetProperty("type").GetString());
        Assert.AreEqual("Rows to return.", schema.GetProperty("properties").GetProperty("limit").GetProperty("description").GetString());
        var required = schema.GetProperty("required").EnumerateArray().Select(item => item.GetString()).ToArray();
        CollectionAssert.AreEqual(new[] { "symbol" }, required);
    }

    [TestMethod]
    public void Schema_OfAToolWithoutArguments_IsAnEmptyObject()
    {
        var schema = JsonDocument.Parse(AiToolBridge.Schema([])).RootElement;

        Assert.AreEqual(0, schema.GetProperty("properties").EnumerateObject().Count());
        Assert.AreEqual(0, schema.GetProperty("required").GetArrayLength());
    }
}
