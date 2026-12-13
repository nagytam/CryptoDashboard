using System.Globalization;
using System.Text.Json;
using CryptoDashboard.Application.PensionFunds;
using CryptoDashboard.Domain.PensionFunds;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The interest rates the pension funds pay on the retirement assets: the BVG minimum and the averages.</summary>
public sealed class GetPensionFundRatesTool(IPensionFundRates rates, TimeProvider time) : IAiTool
{
    public string Name => "get_pension_fund_rates";

    public string Description =>
        "Gets the interest rates Swiss pension funds pay on retirement assets (Altersguthaben) of the occupational pension (BVG/LPP): " +
        "the legal BVG minimum rate per year since 1985, and the average rate the funds credited, from the pension fund studies. " +
        "Give a year to narrow the answer to that year.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("year", "integer", "Only this year, such as 2025. Leave out for the current rate and the history.", Required: false),
        new("limit", "integer", "How many years of the BVG minimum history to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var result = FeedText.FirstFrom(PensionFundRateSources.All, source => rates.For(source.Name));
        if (result is null)
        {
            return Task.FromResult(FeedText.NoData("pension fund rate"));
        }

        var currentYear = time.GetUtcNow().Year;
        var year = FeedText.Decimal(arguments, "year");
        var bvg = result.BvgMinimum;
        var inForce = bvg.LastOrDefault(entry => entry.Year <= currentYear);
        var next = bvg.FirstOrDefault(entry => entry.Year == currentYear + 1);

        var nextRate = next is null ? "." : $", {next.Year}: {Percent(next.RatePercent)}.";

        var header = $"{result.SourceName} as of {PriceTools.Date(result.AsOf)}. " +
                     (inForce is null
                         ? "No BVG minimum rate is listed for the current year."
                         : $"BVG minimum rate in {inForce.Year}: {Percent(inForce.RatePercent)}" +
                           nextRate);

        var averageRows = result.Averages
            .Where(entry => year is null || entry.Year == (int)year)
            .Select(entry => $"{entry.Year} {entry.Study}: average {Percent(entry.RatePercent)}" +
                             $" ({entry.Basis}{(entry.FundCount is { } count ? $", {count} funds" : string.Empty)}).")
            .ToList();

        var bvgRows = bvg
            .Where(entry => year is null || entry.Year == (int)year)
            .OrderByDescending(entry => entry.Year)
            .Select(entry => $"{entry.Year}: {Percent(entry.RatePercent)}")
            .ToList();

        var limit = FeedText.Limit(arguments);
        var lines = new List<string> { header };
        if (year is not null && bvgRows.Count == 0 && averageRows.Count == 0)
        {
            lines.Add($"No pension fund rate is listed for {(int)year}.");
            return Task.FromResult(string.Join(Environment.NewLine, lines));
        }

        if (bvgRows.Count > 0)
        {
            lines.Add(FeedText.Rows(bvgRows, limit, "years of the BVG minimum rate"));
        }

        if (averageRows.Count > 0)
        {
            lines.Add(string.Join(Environment.NewLine, averageRows));
        }
        else
        {
            lines.Add("No average pension fund rate is compiled for this period.");
        }

        return Task.FromResult(string.Join(Environment.NewLine, lines));
    }

    private static string Percent(decimal ratePercent) =>
        ratePercent.ToString("0.00", CultureInfo.InvariantCulture) + "%";
}
