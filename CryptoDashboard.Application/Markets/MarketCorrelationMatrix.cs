using CryptoDashboard.Application.Economy;

namespace CryptoDashboard.Application.Markets;

/// <summary>A named asset of the correlation matrix, with its group (such as "Coins") and its daily percentage changes.</summary>
public sealed record MatrixAsset(string Name, string Group, IReadOnlyList<(DateOnly Date, decimal Value)> Changes);

/// <summary>
/// The correlation of every pair of assets: a square matrix in the order of the assets. Each cell is the Pearson correlation of the
/// two daily changes over the dates both assets have, from <c>start</c> on. The matrix is symmetric, and its diagonal is each asset with itself.
/// </summary>
/// <remarks>
/// The matrix runs in the browser, so the assets are laid out once on one shared date axis, as doubles, and each pair is a single pass over
/// that axis. <see cref="CorrelationStatistics.Between(IReadOnlyList{ValueTuple{DateOnly, decimal}}, IReadOnlyList{ValueTuple{DateOnly, decimal}})"/>
/// gives the same coefficient for one pair; it converts every value of every pair, which is far slower across a whole matrix.
/// </remarks>
public static class MarketCorrelationMatrix
{
    /// <summary>The correlations of all pairs. Cells without a coefficient (too few shared dates, or no change) hold a null coefficient.</summary>
    public static IReadOnlyList<IReadOnlyList<Correlation>> Build(IReadOnlyList<MatrixAsset> assets, DateOnly? start)
    {
        var series = assets.Select(asset => MarketCorrelations.Since(asset.Changes, start)).ToList();
        var dates = series.SelectMany(points => points.Select(point => point.Date)).Distinct().OrderBy(date => date).ToList();
        var position = new Dictionary<DateOnly, int>(dates.Count);
        for (var i = 0; i < dates.Count; i++)
        {
            position[dates[i]] = i;
        }

        var values = series.Select(points => Axis(points, position, dates.Count)).ToList();
        var cells = new Correlation[assets.Count][];
        for (var row = 0; row < assets.Count; row++)
        {
            cells[row] = new Correlation[assets.Count];
        }

        for (var row = 0; row < assets.Count; row++)
        {
            for (var column = row; column < assets.Count; column++)
            {
                var correlation = Pearson(values[row], values[column]);
                cells[row][column] = correlation;
                cells[column][row] = correlation;
            }
        }

        return cells.Select(row => (IReadOnlyList<Correlation>)row).ToList();
    }

    /// <summary>
    /// The strongest positive and negative pairs of a matrix built by <see cref="Build"/>, each pair of assets listed once.
    /// Cells without a coefficient are left out.
    /// </summary>
    public static CorrelationLeaders Leaders(IReadOnlyList<MatrixAsset> assets, IReadOnlyList<IReadOnlyList<Correlation>> matrix, int count)
    {
        var pairs = new List<CorrelatedPair>();
        for (var row = 0; row < assets.Count; row++)
        {
            for (var column = row + 1; column < assets.Count; column++)
            {
                var cell = matrix[row][column];
                if (cell.Coefficient is { } coefficient)
                {
                    pairs.Add(new CorrelatedPair(assets[row].Name, assets[column].Name, coefficient, cell.Observations));
                }
            }
        }

        return TopCorrelations.Leaders(pairs, count);
    }

    /// <summary>The values of one asset on the shared date axis, with NaN for the dates it has no value for.</summary>
    private static double[] Axis(IReadOnlyList<(DateOnly Date, decimal Value)> points, Dictionary<DateOnly, int> position, int length)
    {
        var axis = new double[length];
        Array.Fill(axis, double.NaN);
        foreach (var (date, value) in points)
        {
            axis[position[date]] = (double)value;
        }

        return axis;
    }

    /// <summary>The Pearson correlation of two axes over the dates both have a value for, with the same rules as <see cref="CorrelationStatistics"/>.</summary>
    private static Correlation Pearson(double[] first, double[] second)
    {
        var count = 0;
        double sumX = 0, sumY = 0, sumXX = 0, sumYY = 0, sumXY = 0;
        for (var i = 0; i < first.Length; i++)
        {
            double x = first[i], y = second[i];
            if (double.IsNaN(x) || double.IsNaN(y))
            {
                continue;
            }

            count++;
            sumX += x;
            sumY += y;
            sumXX += x * x;
            sumYY += y * y;
            sumXY += x * y;
        }

        if (count < CorrelationStatistics.MinObservations)
        {
            return new Correlation(null, count);
        }

        var covariance = sumXY - sumX * sumY / count;
        var varianceX = sumXX - sumX * sumX / count;
        var varianceY = sumYY - sumY * sumY / count;

        // A series that does not change has a variance of rounding error only, so it counts as flat.
        if (varianceX <= sumXX * 1e-12 || varianceY <= sumYY * 1e-12)
        {
            return new Correlation(null, count);
        }

        return new Correlation((decimal)Math.Clamp(covariance / Math.Sqrt(varianceX * varianceY), -1, 1), count);
    }
}
