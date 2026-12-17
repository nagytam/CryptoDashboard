using System.Net;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoUpdater.Tests;

[TestClass]
public class BitcoinNetworkUpdaterTests
{
    private const string Header = "Date;HashRateThs;Difficulty;Transactions;FeesUsd;UniqueAddresses";

    [TestMethod]
    public async Task A_chart_that_404s_for_the_whole_history_is_read_for_ten_years()
    {
        using var http = new HttpClient(new ChartHandler(fullHistoryMissing: true));
        var updater = new BitcoinNetworkUpdater(http);

        var (values, recent) = await updater.FetchChartAsync("n-transactions");

        Assert.IsTrue(recent);
        Assert.AreEqual(2, values.Count);
    }

    [TestMethod]
    public async Task A_chart_with_the_whole_history_is_not_marked_recent()
    {
        using var http = new HttpClient(new ChartHandler(fullHistoryMissing: false));
        var updater = new BitcoinNetworkUpdater(http);

        var (_, recent) = await updater.FetchChartAsync("hash-rate");

        Assert.IsFalse(recent);
    }

    [TestMethod]
    public async Task Rows_before_the_recent_window_are_kept_from_the_stored_file()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "BitcoinNetwork.txt.gz");
            await GzipFile.WriteLinesAsync(path,
            [
                Header,
                "2026-12-13;7;7;7;7;7",
                "2026-12-14;8;8;8;8;8",
                "2026-12-15;9;9;9;9;9",
            ]);

            using var http = new HttpClient(new ChartHandler(fullHistoryMissing: true));
            var updater = new BitcoinNetworkUpdater(http);

            // The window starts on 2026-12-15, so that day and the next are fetched and the two days before come from the stored file.
            var changed = await updater.UpdateAsync(path, new DateOnly(2026, 12, 17));

            var lines = GzipFile.ReadLines(path);
            CollectionAssert.AreEqual(
                new List<string>
                {
                    Header,
                    "2026-12-13;7;7;7;7;7",
                    "2026-12-14;8;8;8;8;8",
                    "2026-12-15;1;1;1;1;1",
                    "2026-12-16;1;1;1;1;1",
                },
                lines);
            Assert.IsTrue(changed);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Serves every chart: the whole history with 404 when <paramref name="fullHistoryMissing"/>, and two days of values for the ten-year window.</summary>
    private sealed class ChartHandler(bool fullHistoryMissing) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!.ToString();
            if (url.Contains("timespan=all", StringComparison.Ordinal) && fullHistoryMissing)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{\"status\":\"not-found\"}") });
            }

            var first = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();
            var second = first + 86_400;
            var json = $"{{\"status\":\"ok\",\"values\":[{{\"x\":{first},\"y\":1}},{{\"x\":{second},\"y\":1}}]}}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
