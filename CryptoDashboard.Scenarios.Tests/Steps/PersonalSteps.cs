using CryptoDashboard.Scenarios.Tests.Support;
using Microsoft.Playwright;
using Reqnroll;

namespace CryptoDashboard.Scenarios.Tests.Steps;

// Steps for the holdings, watchlist and alerts: typing into fields, choosing options, uploading a file.
[Binding]
public sealed class PersonalSteps(ScenarioContext scenario)
{
    private IPage Page => scenario.Get<BrowserSession>().Page;

    [When("I choose {string} in the list labelled {string}")]
    public async Task WhenIChooseInTheListLabelled(string option, string label)
    {
        await Page.GetByLabel(label, new() { Exact = true }).First.SelectOptionAsync(new SelectOptionValue { Label = option });
    }

    [When("I choose {string} in the list with id {string}")]
    public async Task WhenIChooseInTheListWithId(string option, string id)
    {
        await Page.Locator($"#{id}").SelectOptionAsync(new SelectOptionValue { Label = option });
    }

    [When("I enter {string} in the field labelled {string}")]
    public async Task WhenIEnterInTheFieldLabelled(string value, string label)
    {
        await Page.GetByLabel(label, new() { Exact = true }).First.FillAsync(value);
    }

    [When("I enter {string} in the field with id {string}")]
    public async Task WhenIEnterInTheFieldWithId(string value, string id)
    {
        await Page.Locator($"#{id}").FillAsync(value);
    }

    [When("I click the button {string}")]
    public async Task WhenIClickTheButton(string name)
    {
        await Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true }).First.ClickAsync();
    }

    [Then("I see the table row {string}")]
    public async Task ThenISeeTheTableRow(string text)
    {
        await Assertions.Expect(Page.Locator("tbody tr").Filter(new() { HasText = text }).First)
            .ToBeVisibleAsync(new() { Timeout = Timeouts.Render });
    }

    [When("I import the holdings file:")]
    public async Task WhenIImportTheHoldingsFile(string xml)
    {
        var path = Path.Combine(Path.GetTempPath(), $"holdings-{Guid.NewGuid():N}.xml");
        await File.WriteAllTextAsync(path, xml);
        try
        {
            await Page.Locator("#holdings-file").SetInputFilesAsync(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
