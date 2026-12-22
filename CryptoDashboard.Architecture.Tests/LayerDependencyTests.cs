using Microsoft.VisualStudio.TestTools.UnitTesting;
using static CryptoDashboard.Architecture.Tests.ArchitectureRules;
using static CryptoDashboard.Architecture.Tests.RepositoryLayout;

namespace CryptoDashboard.Architecture.Tests;

/// <summary>
/// The clean architecture dependency rule: source code may depend only inward. Domain is the innermost layer, Application
/// depends on Domain, Infrastructure and Presentation depend on Application, and nothing depends on the host or on the
/// updater. The rules read the imports of each project's files with ArchUnitNET.
/// </summary>
[TestClass]
public class LayerDependencyTests
{
    [TestMethod]
    public async Task Domain_DependsOnNothingButTheBaseClassLibrary()
    {
        // The innermost layer may use the .NET base class library and its own namespaces only.
        var violations = await CheckAsync(DomainLayer, import =>
            IsSystem(import) || InNamespace(import, DomainLayer));

        Assert.AreEqual(0, violations.Count, Describe(violations));
    }

    [TestMethod]
    public async Task Application_DependsOnlyOnDomainAndTheBaseClassLibrary()
    {
        // Application holds the use cases and the ports, so it may not know about any outer layer. Its DependencyInjection
        // file registers the services with the Microsoft.Extensions abstractions, which the shared framework provides.
        var violations = await CheckAsync(ApplicationLayer, import =>
            IsSystem(import)
            || InNamespace(import, "Microsoft.Extensions")
            || InNamespace(import, ApplicationLayer)
            || InNamespace(import, DomainLayer));

        Assert.AreEqual(0, violations.Count, Describe(violations));
    }

    [TestMethod]
    public async Task Infrastructure_DoesNotDependOnPresentationOrTheHost()
    {
        // Infrastructure implements the ports of Application. It may use any package, but not the UI or the host.
        var violations = await CheckAsync(InfrastructureLayer, import =>
            !InNamespace(import, PresentationLayer)
            && !InAnyNamespace(import, PresentationNamespaces)
            && !InAnyNamespace(import, HostNamespaces)
            && !InNamespace(import, UpdaterLayer));

        Assert.AreEqual(0, violations.Count, Describe(violations));
    }

    [TestMethod]
    public async Task Presentation_DoesNotDependOnInfrastructureOrTheHost()
    {
        // The UI works through the Application layer. It must not use the Infrastructure implementations directly.
        var violations = await CheckAsync(PresentationLayer, import =>
            !InNamespace(import, InfrastructureLayer)
            && !InAnyNamespace(import, HostNamespaces)
            && !InNamespace(import, UpdaterLayer));

        Assert.AreEqual(0, violations.Count, Describe(violations));
    }

    [TestMethod]
    public async Task Updater_DependsOnlyOnDomainDataFeedsAndTheBaseClassLibrary()
    {
        // The updater is a console app that fetches market data. It shares the Domain rules with the app, and writes the
        // datafeed archive through the DataFeeds project, which is the only place that uses the database package.
        var violations = await CheckAsync(UpdaterLayer, import =>
            IsSystem(import)
            || InNamespace(import, UpdaterLayer)
            || InNamespace(import, DomainLayer)
            || InNamespace(import, DataFeedsLayer));

        Assert.AreEqual(0, violations.Count, Describe(violations));
    }

    private static string Describe(IReadOnlyList<string> violations) =>
        "Layer dependency rule broken:" + Environment.NewLine + string.Join(Environment.NewLine, violations);
}
