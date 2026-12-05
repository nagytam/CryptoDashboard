using CryptoDashboard.Components;
using CryptoDashboard.Domain.StockIndices;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Services;

/// <summary>The chart ranges of the network, market and security pages, and the points of a chart over one of them.</summary>
public static class SeriesRange
{
    /// <summary>The ranges the pages offer, shortest first.</summary>
    public static readonly StockIndexTimeframe[] Options =
    [
        StockIndexTimeframe.Month,
        StockIndexTimeframe.Year,
        StockIndexTimeframe.FiveYears,
        StockIndexTimeframe.All,
    ];

    public static string Label(StockIndexTimeframe range) => range switch
    {
        StockIndexTimeframe.Month => T("1 month"),
        StockIndexTimeframe.Year => T("1 year"),
        StockIndexTimeframe.FiveYears => T("5 years"),
        _ => T("All"),
    };

    /// <summary>The first day of a range counted back from the latest day.</summary>
    public static DateOnly Start(DateOnly latest, StockIndexTimeframe range) => range switch
    {
        StockIndexTimeframe.Month => latest.AddMonths(-1),
        StockIndexTimeframe.Year => latest.AddYears(-1),
        StockIndexTimeframe.FiveYears => latest.AddYears(-5),
        _ => DateOnly.MinValue,
    };

    /// <summary>
    /// The points of a chart: the rows of the range, oldest first, that have a value. <paramref name="rows"/> must be
    /// ordered oldest first, and the range is counted back from its last row.
    /// </summary>
    public static IReadOnlyList<SeriesPoint> Points<T>(IReadOnlyList<T> rows, Func<T, DateOnly> date, Func<T, decimal?> value, StockIndexTimeframe range)
    {
        if (rows.Count == 0)
        {
            return [];
        }

        var start = Start(date(rows[^1]), range);
        var points = new List<SeriesPoint>();
        foreach (var row in rows)
        {
            if (date(row) >= start && value(row) is { } number)
            {
                points.Add(new SeriesPoint(date(row), number));
            }
        }

        return points;
    }

    /// <summary>The last value of the rows that has one, or null when none has.</summary>
    public static decimal? Latest<T>(IReadOnlyList<T> rows, Func<T, decimal?> value) =>
        rows.Select(value).LastOrDefault(number => number is not null);
}
