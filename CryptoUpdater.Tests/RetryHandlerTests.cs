using System.Net;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class RetryHandlerTests
{
    private const string Url = "https://example.test/data";

    [TestMethod]
    public async Task A_passing_server_error_is_retried()
    {
        var inner = new ScriptedHandler(_ => Answer(HttpStatusCode.ServiceUnavailable), _ => Answer(HttpStatusCode.OK));
        using var http = Client(inner);

        using var response = await http.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(2, inner.Calls);
    }

    [TestMethod]
    public async Task A_network_error_is_retried()
    {
        var inner = new ScriptedHandler(_ => throw new HttpRequestException("Connection reset."), _ => Answer(HttpStatusCode.OK));
        using var http = Client(inner);

        using var response = await http.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(2, inner.Calls);
    }

    [TestMethod]
    public async Task An_attempt_that_takes_too_long_is_retried()
    {
        var inner = new ScriptedHandler(
            async token =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            _ => Answer(HttpStatusCode.OK));
        using var http = Client(inner, TimeSpan.FromMilliseconds(50));

        using var response = await http.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(2, inner.Calls);
    }

    [TestMethod]
    public async Task A_server_that_keeps_failing_is_tried_three_times_and_its_answer_passed_on()
    {
        var inner = new ScriptedHandler(_ => Answer(HttpStatusCode.TooManyRequests));
        using var http = Client(inner);

        using var response = await http.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.AreEqual(3, inner.Calls);
    }

    [TestMethod]
    public async Task A_missing_page_is_not_retried()
    {
        var inner = new ScriptedHandler(_ => Answer(HttpStatusCode.NotFound));
        using var http = Client(inner);

        using var response = await http.GetAsync(Url);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(1, inner.Calls);
    }

    private static HttpClient Client(HttpMessageHandler inner, TimeSpan? attemptTimeout = null) =>
        new(new RetryHandler(inner, attemptTimeout, TimeSpan.FromMilliseconds(1)));

    private static Task<HttpResponseMessage> Answer(HttpStatusCode status) => Task.FromResult(new HttpResponseMessage(status));

    /// <summary>Answers each call with the next step; the last step repeats.</summary>
    private sealed class ScriptedHandler(params Func<CancellationToken, Task<HttpResponseMessage>>[] steps) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            steps[Math.Min(Calls++, steps.Length - 1)](cancellationToken);
    }
}
