using System.Net;

namespace CryptoUpdater;

/// <summary>
/// Repeats a GET request that failed for a passing reason: a network error, an attempt that took too long, HTTP 408,
/// 429 or 5xx. One such failure would otherwise fail the whole run, and a failed run publishes nothing. Other requests
/// and other statuses are passed through as they are. After the last attempt the response or the exception is passed on.
/// </summary>
internal sealed class RetryHandler(HttpMessageHandler inner, TimeSpan? attemptTimeout = null, TimeSpan? firstDelay = null)
    : DelegatingHandler(inner)
{
    private const int Attempts = 3;

    // A server can ask for a long wait in Retry-After; the run does not wait longer than this.
    private static readonly TimeSpan LongestDelay = TimeSpan.FromSeconds(30);

    private readonly TimeSpan _attemptTimeout = attemptTimeout ?? TimeSpan.FromSeconds(30);
    private readonly TimeSpan _firstDelay = firstDelay ?? TimeSpan.FromSeconds(2);

    /// <summary>The HttpClient timeout that leaves room for every attempt and the waits between them.</summary>
    public static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(180);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var attempt = 0;
        while (true)
        {
            attempt++;
            var delay = _firstDelay * attempt;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_attemptTimeout);
            try
            {
                var response = await base.SendAsync(request, timeout.Token);
                if (attempt == Attempts || !IsTransient(response.StatusCode))
                {
                    return response;
                }

                if (response.Headers.RetryAfter?.Delta is { } asked && asked > delay)
                {
                    delay = asked < LongestDelay ? asked : LongestDelay;
                }

                Console.Error.WriteLine($"[retry] {request.RequestUri?.Host} answered HTTP {(int)response.StatusCode}, attempt {attempt} of {Attempts}.");
                response.Dispose();
            }
            catch (Exception ex) when (attempt < Attempts
                && !cancellationToken.IsCancellationRequested
                && ex is HttpRequestException or OperationCanceledException)
            {
                Console.Error.WriteLine($"[retry] {request.RequestUri?.Host}: {ex.Message} Attempt {attempt} of {Attempts}.");
            }

            await Task.Delay(delay, cancellationToken);
        }
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)status >= 500;
}
