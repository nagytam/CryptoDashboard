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

    /// <summary>The JSON of a POST request with a JSON body, as a JSON-RPC call needs. Throws when the source does not answer with a success status.</summary>
    public static async Task<JsonDocument> PostJsonAsync(HttpClient http, string url, string body)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(url, content);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>A number of a JSON object, or zero when the property is missing or null.</summary>
    public static decimal Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : 0m;

    /// <summary>The UTC day of a Unix time in seconds.</summary>
    public static DateOnly DayOf(long unixSeconds) =>
        DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime);
}
