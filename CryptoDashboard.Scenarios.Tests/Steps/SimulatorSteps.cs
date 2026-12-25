using CryptoDashboard.Scenarios.Tests.Support;
using TNagy.Webwright;
using Reqnroll;

namespace CryptoDashboard.Scenarios.Tests.Steps;

// Steps for the checkboxes of the simulator's strategy comparison.
[Binding]
public sealed class SimulatorSteps(ScenarioContext scenario)
{
    // The client renders after WebAssembly starts, so assertions wait this long before failing.

    private IPage Page => scenario.Get<BrowserSession>().Page;

    private ILocator Box(string label) => Page.GetByRole(AriaRole.Checkbox, new() { Name = label, Exact = true });

    [When("I check the box {string}")]
    public async Task WhenICheckTheBox(string label) => await SetBoxAsync(label, check: true);

    [When("I uncheck the box {string}")]
    public async Task WhenIUncheckTheBox(string label) => await SetBoxAsync(label, check: false);

    [Then("the box {string} is checked")]
    public async Task ThenTheBoxIsChecked(string label)
    {
        await Assertions.Expect(Box(label)).ToBeCheckedAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    [Then("the box {string} is not checked")]
    public async Task ThenTheBoxIsNotChecked(string label)
    {
        await Assertions.Expect(Box(label)).Not.ToBeCheckedAsync(new AssertionOptions { Timeout = Timeouts.Render });
    }

    // Syncfusion draws the chart in a script after the page renders. Waiting until its drawing is in the page keeps the
    // scenario from ending, and the browser from closing, while the chart is still being set up.
    [Then("the comparison chart is drawn")]
    public async Task ThenTheComparisonChartIsDrawn() =>
        await Assertions.Expect(Page.Locator(".e-chart svg").First).ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });

    private async Task SetBoxAsync(string label, bool check)
    {
        var box = Box(label);
        await Assertions.Expect(box).ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });

        // Without a Syncfusion license key the trial dialog covers the page, so the box is clicked in the DOM.
        await box.EvaluateAsync("input => input.click()");

        if (check)
        {
            await Assertions.Expect(box).ToBeCheckedAsync();
        }
        else
        {
            await Assertions.Expect(box).Not.ToBeCheckedAsync();
        }
    }
}
