using CryptoDashboard.Scenarios.Tests.Support;
using CryptoDashboard.Services;
using TNagy.Webwright;
using Reqnroll;

namespace CryptoDashboard.Scenarios.Tests.Steps;

// Steps for the price forecast page: choosing the horizon and counting the forecast days.
[Binding]
public sealed class ForecastSteps(ScenarioContext scenario)
{
    private IPage Page => scenario.Get<BrowserSession>().Page;

    [When("I choose the forecast horizon {string}")]
    public async Task WhenIChooseTheForecastHorizon(string label)
    {
        var horizon = Page.GetByTestId(TestIds.ForecastHorizon);
        await Assertions.Expect(horizon).ToBeVisibleAsync(new AssertionOptions { Timeout = Timeouts.Render });
        await horizon.SelectOptionAsync(new SelectOptionValue { Label = label });
    }

    [Then("the forecast table has {int} days")]
    public async Task ThenTheForecastTableHasDays(int days)
    {
        await Assertions.Expect(Page.GetByTestId(TestIds.ForecastTable).Locator("tbody tr"))
            .ToHaveCountAsync(days, new AssertionOptions { Timeout = Timeouts.Render });
    }
}
