using System.Xml.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CryptoDashboard.Architecture.Tests.RepositoryLayout;

namespace CryptoDashboard.Architecture.Tests;

/// <summary>
/// The project references are the layer dependencies the build enforces. A reference that no source file uses still
/// links the layers, so the references are checked as well as the imports.
/// </summary>
[TestClass]
public class ProjectReferenceTests
{
    [TestMethod]
    public void Domain_ReferencesNoProject()
    {
        AssertReferencesWithin(DomainLayer, allowed: []);
    }

    [TestMethod]
    public void DataFeeds_ReferencesNoProject()
    {
        AssertReferencesWithin(DataFeedsLayer, allowed: []);
    }

    [TestMethod]
    public void Application_ReferencesOnlyDomain()
    {
        AssertReferencesWithin(ApplicationLayer, allowed: [DomainLayer]);
    }

    [TestMethod]
    public void Infrastructure_ReferencesOnlyApplicationAndDomain()
    {
        AssertReferencesWithin(InfrastructureLayer, allowed: [ApplicationLayer, DomainLayer, DataFeedsLayer]);
    }

    [TestMethod]
    public void Presentation_ReferencesOnlyApplicationAndDomain()
    {
        AssertReferencesWithin(PresentationLayer, allowed: [ApplicationLayer, DomainLayer]);
    }

    [TestMethod]
    public void Updater_ReferencesOnlyDomainAndTheDataFeeds()
    {
        AssertReferencesWithin(UpdaterLayer, allowed: [DomainLayer, DataFeedsLayer]);
    }

    private static void AssertReferencesWithin(string projectName, string[] allowed)
    {
        var projectPath = Path.Combine(Root, ProjectFile(projectName));
        var referenced = XDocument.Load(projectPath)
            .Descendants("ProjectReference")
            .Select(reference => reference.Attribute("Include")?.Value ?? string.Empty)
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/').Split('/').Last()))
            .ToArray();

        var forbidden = referenced.Except(allowed).ToArray();

        CollectionAssert.AreEqual(
            Array.Empty<string>(),
            forbidden,
            $"{projectName} references a project outside its allowed layers: {string.Join(", ", forbidden)}");
    }
}
