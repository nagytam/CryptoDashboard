using CryptoDashboard.Scenarios.Tests.Support;
using TNagy.Webwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Reqnroll;

namespace CryptoDashboard.Scenarios.Tests.Steps;

// Steps that drive the browser and check what is on the page. They are shared by all feature files.
[Binding]
public sealed class BrowserSteps(ScenarioContext scenario)
{
    // The client renders after WebAssembly starts, so assertions wait this long before failing.

    private BrowserSession Browser => scenario.Get<BrowserSession>();

    private IPage Page => Browser.Page;

    [Given("I open the dashboard")]
    public async Task GivenIOpenTheDashboard()
    {
        await Page.GotoAsync(Browser.BaseAddress.ToString());
    }

    [Given("I open the page {string}")]
    public async Task GivenIOpenThePage(string route)
    {
        await Page.GotoAsync(new Uri(Browser.BaseAddress, route).ToString());
    }

    // The tabs of the settings page have the tab role, not the button role.
    [When("I open the tab {string}")]
    public async Task WhenIOpenTheTab(string name)
    {
        await Page.GetByRole(AriaRole.Tab, new() { Name = name, Exact = true }).ClickAsync();
    }

    // A page opened by its address, for when the header menu cannot be used, e.g. while a banner covers it.
    [When("I go to the page {string}")]
    public async Task WhenIGoToThePage(string route)
    {
        await Page.GotoAsync(new Uri(Browser.BaseAddress, route).ToString());
    }

    [When("I click {string} in the main menu")]
    public async Task WhenIClickInTheMainMenu(string menuItem)
    {
        // The menu panel is only on the page while it is open, so it is opened first.
        await Page.GetByRole(AriaRole.Button, new() { Name = "Menu", Exact = true }).ClickAsync();
        await Page.Locator("nav[aria-label='Main']")
            .GetByRole(AriaRole.Link, new() { Name = menuItem, Exact = true })
            .ClickAsync();
    }

    [When("I click the link {string}")]
    public async Task WhenIClickTheLink(string name)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true }).First.ClickAsync();
    }

    [When("I open the chart of {string}")]
    public async Task WhenIOpenTheChartOf(string coinName)
    {
        await Page.GetByRole(AriaRole.Link, new() { Name = $"Chart of {coinName}", Exact = true }).ClickAsync();
    }

    [Then("I see the page heading {string}")]
    public async Task ThenISeeThePageHeading(string heading)
    {
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = heading, Level = 1, Exact = true }))
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [Then("I see the section {string}")]
    public async Task ThenISeeTheSection(string heading)
    {
        await Assertions.Expect(Page.GetByRole(AriaRole.Heading, new() { Name = heading, Level = 2, Exact = true }))
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [Then("I see the column header {string}")]
    public async Task ThenISeeTheColumnHeader(string header)
    {
        await Assertions.Expect(Page.GetByRole(AriaRole.Columnheader, new() { Name = header, Exact = true }))
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [Then("I see the link {string}")]
    public async Task ThenISeeTheLink(string name)
    {
        await Assertions.Expect(Page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true }).First)
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [When("I choose the language {string}")]
    public async Task WhenIChooseTheLanguage(string language)
    {
        // A marker on the window is lost when the page reloads, so it shows whether the page was reloaded.
        await Page.EvaluateAsync("window.languageTestMarker = 'kept'");
        await Page.Locator("#language-select").SelectOptionAsync(new SelectOptionValue { Label = language });
    }

    [Then("I see the button {string}")]
    public async Task ThenISeeTheButton(string name)
    {
        await Assertions.Expect(Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }))
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [Then("the page was not reloaded")]
    public async Task ThenThePageWasNotReloaded()
    {
        var marker = await Page.EvaluateAsync<string?>("window.languageTestMarker ?? null");
        Assert.AreEqual("kept", marker, "The page was reloaded: the window marker is gone.");
    }

    [Then("I see the text {string}")]
    public async Task ThenISeeTheText(string text)
    {
        await Assertions.Expect(Page.GetByText(text).First)
            .ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }
}
