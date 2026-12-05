using System.Text.Json;

namespace CryptoUpdater.Market;

/// <summary>Reads the JSON of the market sources.</summary>
internal static class MarketHttp
{
    /// <summary>The JSON of a GET request. Throws when the source does not answer with a success status.</summary>
    public static async Task<JsonDocument> GetJsonAsync(HttpClient http, string url)
    {
        using var response = await http.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>The UTC day of a Unix time in seconds.</summary>
    public static DateOnly DayOf(long unixSeconds) =>
        DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime);
}
