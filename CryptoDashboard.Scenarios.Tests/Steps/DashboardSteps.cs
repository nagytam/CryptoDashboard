using CryptoDashboard.Scenarios.Tests.Support;
using CryptoDashboard.Services;
using Microsoft.Playwright;
using Reqnroll;

namespace CryptoDashboard.Scenarios.Tests.Steps;

[Binding]
public sealed class DashboardSteps(ScenarioContext scenario)
{
    private const float RenderTimeout = 60_000;

    [Then("each coin on the dashboard has a chart link")]
    public async Task ThenEachCoinOnTheDashboardHasAChartLink()
    {
        var page = scenario.Get<BrowserSession>().Page;

        await Assertions.Expect(page.GetByTestId(TestIds.CoinChartLink).First)
            .ToBeVisibleAsync(new() { Timeout = RenderTimeout });
    }
}
