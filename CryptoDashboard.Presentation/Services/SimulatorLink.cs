using System.Globalization;

namespace CryptoDashboard.Services;

/// <summary>Reads and writes the trade simulator's settings as a query string, so a result can be bookmarked or shared.</summary>
public static class SimulatorLink
{
    /// <summary>Splits a query string such as "?coin=BTCUSDT&amp;fee=0.1" into its decoded key and value pairs.</summary>
    public static IReadOnlyDictionary<string, string> ParseQuery(string? query)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(query))
        {
            return values;
        }

        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = part.IndexOf('=');
            var key = Decode(separator < 0 ? part : part[..separator]);
            values[key] = separator < 0 ? "" : Decode(part[(separator + 1)..]);
        }

        return values;
    }

    /// <summary>Joins the pairs into a query string that starts with "?".</summary>
    public static string BuildQuery(IEnumerable<KeyValuePair<string, string>> values) =>
        "?" + string.Join('&', values.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

    /// <summary>The number stored under the key, or null when it is missing or not a number.</summary>
    public static decimal? Decimal(IReadOnlyDictionary<string, string> query, string key) =>
        query.TryGetValue(key, out var text) && decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    /// <summary>The whole number stored under the key, or null when it is missing or not a whole number.</summary>
    public static int? Int(IReadOnlyDictionary<string, string> query, string key) =>
        query.TryGetValue(key, out var text) && int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    /// <summary>Formats a number the way the query string stores it, independent of the user's culture.</summary>
    public static string Format(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Decode(string text) => Uri.UnescapeDataString(text.Replace('+', ' '));
}
