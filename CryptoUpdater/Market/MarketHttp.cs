using System.Net;
using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>
/// A source that refuses the requests from this machine for legal reasons (HTTP 451). Binance does this to the US addresses
/// of the GitHub-hosted runners, so the market updaters treat it as "not available here", not as a failure of the run.
/// </summary>
internal sealed class SourceUnavailableException(string message) : Exception(message);

/// <summary>Reads the JSON of the market sources.</summary>
internal static class MarketHttp
{
    /// <summary>The JSON of a GET request. Throws when the source does not answer with a success status.</summary>
    public static async Task<JsonDocument> GetJsonAsync(HttpClient http, string url)
    {
        using var response = await http.GetAsync(url);
        ThrowIfUnavailable(response, url);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>The JSON of a POST request with a JSON body, as a JSON-RPC call needs. Throws when the source does not answer with a success status.</summary>
    public static async Task<JsonDocument> PostJsonAsync(HttpClient http, string url, string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(url, content);
        ThrowIfUnavailable(response, url);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static void ThrowIfUnavailable(HttpResponseMessage response, string url)
    {
        if (response.StatusCode == HttpStatusCode.UnavailableForLegalReasons)
        {
            throw new SourceUnavailableException($"{new Uri(url).Host} refuses requests from this address (HTTP 451).");
        }
    }

    /// <summary>A number of a JSON object, or zero when the property is missing or null.</summary>
    public static decimal Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : 0m;

    /// <summary>The UTC day of a Unix time in seconds.</summary>
    public static DateOnly DayOf(long unixSeconds) =>
        DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime);
}
