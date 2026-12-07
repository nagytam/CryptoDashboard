namespace CryptoDashboard.Domain.Portfolio;

/// <summary>What a concentration warning is about: one holding, or the holdings of one institute.</summary>
public enum ConcentrationKind
{
    Holding,
    Institute,
}

/// <summary>
/// A part of the portfolio whose share is above a limit. <see cref="Holding"/> is set for a holding; <see cref="Institute"/>
/// is set for an institute. <see cref="Share"/> is the share of the portfolio's value, from 0 to 1.
/// </summary>
public sealed record ConcentrationWarning(ConcentrationKind Kind, Holding? Holding, string? Institute, decimal Share);

public static class Concentration
{
    /// <summary>The largest share one holding may have before it is flagged: a quarter of the portfolio.</summary>
    public const decimal MaxHoldingShare = 0.25m;

    /// <summary>The largest share the holdings of one institute may have before it is flagged: half the portfolio.</summary>
    public const decimal MaxInstituteShare = 0.5m;

    /// <summary>
    /// The holdings and institutes whose share of the priced portfolio is above their limit, the holdings first, largest
    /// share first. Holdings with no institute are not grouped, so they are never flagged as one institute.
    /// </summary>
    public static IReadOnlyList<ConcentrationWarning> Check(IReadOnlyList<HoldingLine> lines)
    {
        var priced = lines.Where(line => line.Status == HoldingStatus.Priced && line.Value is > 0m).ToList();
        var total = priced.Sum(line => line.Value!.Value);
        if (total <= 0m)
        {
            return [];
        }

        var holdings = priced
            .Where(line => line.Value!.Value / total > MaxHoldingShare)
            .Select(line => new ConcentrationWarning(ConcentrationKind.Holding, line.Holding, null, line.Value!.Value / total))
            .OrderByDescending(warning => warning.Share);

        var institutes = PortfolioBreakdown.ByInstitute(lines)
            .Where(slice => slice.Key != PortfolioBreakdown.NoInstitute && slice.Share > MaxInstituteShare)
            .Select(slice => new ConcentrationWarning(ConcentrationKind.Institute, null, slice.Key, slice.Share))
            .OrderByDescending(warning => warning.Share);

        return holdings.Concat(institutes).ToList();
    }
}
