using System.Globalization;

namespace CryptoDashboard.Services;

/// <summary>
/// The SVG path of each slice of a pie chart drawn in a 100 by 100 viewBox, centred at (50, 50) with a radius of 50.
/// The slices run clockwise from twelve o'clock, one after another.
/// </summary>
public static class PieChartPaths
{
    private const double Centre = 50;
    private const double Radius = 50;

    /// <summary>
    /// One path per share, in order. A share of 0 gives an empty path. Shares that add up to 1 fill the circle; a single
    /// share of 1 is drawn as a full circle, which one arc cannot draw.
    /// </summary>
    public static IReadOnlyList<string> Slices(IReadOnlyList<decimal> shares)
    {
        var paths = new List<string>(shares.Count);
        var start = -Math.PI / 2;
        foreach (var share in shares)
        {
            var fraction = (double)Math.Clamp(share, 0m, 1m);
            if (fraction <= 0)
            {
                paths.Add("");
                continue;
            }

            if (fraction >= 1)
            {
                // Two half-circle arcs, because a single arc from a point back to itself draws nothing.
                paths.Add(string.Create(CultureInfo.InvariantCulture,
                    $"M {Centre} {Centre - Radius} A {Radius} {Radius} 0 1 1 {Centre} {Centre + Radius} A {Radius} {Radius} 0 1 1 {Centre} {Centre - Radius} Z"));
                start += 2 * Math.PI;
                continue;
            }

            var end = start + fraction * 2 * Math.PI;
            var largeArc = fraction > 0.5 ? 1 : 0;
            paths.Add(string.Create(CultureInfo.InvariantCulture,
                $"M {Centre} {Centre} L {X(start)} {Y(start)} A {Radius} {Radius} 0 {largeArc} 1 {X(end)} {Y(end)} Z"));
            start = end;
        }

        return paths;
    }

    // The point on the circle at an angle in radians, measured clockwise from the positive x axis as SVG draws it.
    private static string X(double angle) => (Centre + Radius * Math.Cos(angle)).ToString("0.###", CultureInfo.InvariantCulture);

    private static string Y(double angle) => (Centre + Radius * Math.Sin(angle)).ToString("0.###", CultureInfo.InvariantCulture);
}
