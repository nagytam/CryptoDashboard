using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Application.Formatting;

namespace CryptoDashboard.Application.Assistant;

/// <summary>
/// Argument reading, number wording and list limits shared by the data feed tools. Results go to the model as
/// plain text and, on the browser transport, are cut to a short length, so the lists here are kept short.
/// </summary>
internal static class FeedText
{
    public const int DefaultLimit = 10;
    public const int MaxLimit = 50;

    /// <summary>The argument as trimmed text; null when the model left it out or sent it blank.</summary>
    public static string? Text(IReadOnlyDictionary<string, JsonElement> arguments, string name) =>
        ToolArguments.GetString(arguments, name)?.Trim() is { Length: > 0 } text ? text : null;

    /// <summary>A number argument, accepted as a JSON number or as text.</summary>
    public static decimal? Decimal(IReadOnlyDictionary<string, JsonElement> arguments, string name)
    {
        if (!arguments.TryGetValue(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
            JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }

    /// <summary>How many rows a list shows: the 'limit' argument, between 1 and <see cref="MaxLimit"/>.</summary>
    public static int Limit(IReadOnlyDictionary<string, JsonElement> arguments) =>
        Math.Clamp(ToolArguments.GetInt(arguments, "limit") ?? DefaultLimit, 1, MaxLimit);

    /// <summary>Parses a yyyy-MM-dd argument. Returns false when the text is not such a date.</summary>
    public static bool TryDate(string text, out DateOnly date) => PriceTools.TryParseDate(text, out date);

    public static string NoData(string what) => $"No {what} data is available.";

    public static string Number(decimal? value, string format = "#,##0.##") =>
        value is null ? "n/a" : value.Value.ToString(format, CultureInfo.InvariantCulture);

    /// <summary>A large amount of US dollars, e.g. $1.23T, or n/a.</summary>
    public static string CompactUsd(decimal? value) =>
        value is null ? "n/a" : "$" + PriceFormatting.Compact(value.Value);

    /// <summary>A price in US dollars with cents, or n/a.</summary>
    public static string Usd(decimal? value) =>
        value is null ? "n/a" : "$" + PriceFormatting.Price(value.Value);

    public static string Shorten(string text, int length) =>
        text.Length <= length ? text : text[..(length - 3)].TrimEnd() + "...";

    /// <summary>
    /// Joins the rows, showing at most <paramref name="limit"/> of them and saying how many were left out.
    /// The rows must not be empty.
    /// </summary>
    public static string Rows(IReadOnlyList<string> rows, int limit, string noun)
    {
        var shown = rows.Take(limit).ToList();
        var text = string.Join(Environment.NewLine, shown);
        return rows.Count > shown.Count
            ? $"{text}{Environment.NewLine}Showing {shown.Count} of {rows.Count} {noun}. Ask with a filter to see the others."
            : text;
    }

    /// <summary>The result of the first source that has data, or null when none does.</summary>
    public static TResult? FirstFrom<TSource, TResult>(IEnumerable<TSource> sources, Func<TSource, TResult?> fetch)
        where TResult : class =>
        sources.Select(fetch).FirstOrDefault(result => result is not null);

    /// <summary>True when there is no filter, or the filter equals the code or is part of the name, ignoring case.</summary>
    public static bool Matches(string? filter, string code, string name) =>
        filter is null
        || code.Equals(filter, StringComparison.OrdinalIgnoreCase)
        || name.Contains(filter, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// The percentage change of the last point over the point about a year before it, or null when there is no such
    /// point within two months of that date.
    /// </summary>
    public static decimal? YearOverYear(IReadOnlyList<(DateOnly Date, decimal Value)> points)
    {
        if (points.Count == 0)
        {
            return null;
        }

        var last = points[^1];
        var target = last.Date.AddYears(-1);
        var earlier = points.LastOrDefault(point => point.Date <= target);
        if (earlier.Date == default || target.DayNumber - earlier.Date.DayNumber > 62 || earlier.Value == 0)
        {
            return null;
        }

        return (last.Value - earlier.Value) / earlier.Value * 100m;
    }
}
