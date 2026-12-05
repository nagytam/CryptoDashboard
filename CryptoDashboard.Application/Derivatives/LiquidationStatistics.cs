using CryptoDashboard.Domain.Derivatives;

namespace CryptoDashboard.Application.Derivatives;

/// <summary>Totals and grids of the liquidations, kept free of UI code so they can be tested directly.</summary>
public static class LiquidationStatistics
{
    /// <summary>The long and short liquidations of a coin on each day, oldest first. Days without a row are left out.</summary>
    public static IReadOnlyList<LiquidationDayTotal> DailyTotals(IEnumerable<LiquidationBucket> rows, string symbol) =>
        rows.Where(row => row.Symbol == symbol)
            .GroupBy(row => row.Date)
            .OrderBy(group => group.Key)
            .Select(group => new LiquidationDayTotal(group.Key, group.Sum(row => row.LongUsd), group.Sum(row => row.ShortUsd)))
            .ToList();

    /// <summary>
    /// The liquidations of a coin from a day on, as a grid. The price range of the rows is split into <paramref name="bandCount"/>
    /// equal bands, highest first, and each cell holds the USD liquidated in its band on its day. Empty when the coin has no rows.
    /// </summary>
    public static LiquidationHeatmap Heatmap(IEnumerable<LiquidationBucket> rows, string symbol, DateOnly from, int bandCount)
    {
        var selected = rows.Where(row => row.Symbol == symbol && row.Date >= from).ToList();
        if (selected.Count == 0 || bandCount < 1)
        {
            return new LiquidationHeatmap([], [], []);
        }

        var dates = selected.Select(row => row.Date).Distinct().OrderBy(date => date).ToList();
        var low = selected.Min(row => row.Price);
        var high = selected.Max(row => row.Price);
        var width = high > low ? (high - low) / bandCount : 1m;

        // The bands are listed highest first, so the band of a price is counted from the top.
        var bands = Enumerable.Range(0, bandCount)
            .Select(index => (Low: low + width * index, High: low + width * (index + 1)))
            .Reverse()
            .ToList();
        var columnOf = dates.Select((date, index) => (date, index)).ToDictionary(pair => pair.date, pair => pair.index);
        var values = bands.Select(_ => (decimal[])new decimal[dates.Count]).ToArray();

        foreach (var row in selected)
        {
            var fromBottom = high > low ? Math.Min(bandCount - 1, (int)((row.Price - low) / width)) : 0;
            var rowIndex = bandCount - 1 - fromBottom;
            values[rowIndex][columnOf[row.Date]] += row.TotalUsd;
        }

        return new LiquidationHeatmap(dates, bands, values.Select(row => (IReadOnlyList<decimal>)row).ToList());
    }
}
