using System.Net;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class FredSeriesUpdaterTests
{
    [TestMethod]
    public async Task A_withdrawn_series_throws_the_withdrawn_exception()
    {
        using var http = new HttpClient(new StatusHandler(HttpStatusCode.NotFound));
        var updater = new FredSeriesUpdater(http);

        try
        {
            await updater.UpdateAsync(Path.GetTempPath(), "DEXHUUS", "fx/DEXHUUS.txt.gz");
            Assert.Fail("A 404 must throw.");
        }
        catch (FredSeriesWithdrawnException)
        {
        }
    }

    [TestMethod]
    public async Task Other_failed_statuses_are_still_plain_failures()
    {
        using var http = new HttpClient(new StatusHandler(HttpStatusCode.InternalServerError));
        var updater = new FredSeriesUpdater(http);

        try
        {
            await updater.UpdateAsync(Path.GetTempPath(), "DEXUSEU", "fx/DEXUSEU.txt.gz");
            Assert.Fail("A 500 must throw.");
        }
        catch (FredSeriesWithdrawnException)
        {
            Assert.Fail("A 500 must not be treated as a withdrawn series.");
        }
        catch (HttpRequestException)
        {
        }
    }

    private sealed class StatusHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent("") });
    }
}
