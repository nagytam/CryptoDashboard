using System.Text.Json;
using CryptoDashboard.Application.Economy;
using CryptoDashboard.Application.RiskFree;

namespace CryptoDashboard.Application.Assistant;

/// <summary>The latest US consumer price index and the inflation rate over the last year.</summary>
public sealed class GetConsumerPricesTool(IConsumerPriceHistory prices) : IAiTool
{
    public string Name => "get_consumer_prices";

    public string Description =>
        "Gets the latest US consumer price index and the inflation rate over the last year. Use it for questions about inflation or prices in the US.";

    public IReadOnlyList<AiToolParameter> Parameters => [];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var history = prices.UsCpi;
        if (history is null || history.Latest is not { } latest)
        {
            return Task.FromResult(FeedText.NoData("consumer price"));
        }

        var text = $"{history.Name} ({history.Code}) on {PriceTools.Date(latest.Date)}: index {FeedText.Number(latest.Value, "0.000")} ({history.Unit}).";
        if (InflationStatistics.YearOverYearPercent(history).LastOrDefault() is { } inflation)
        {
            text += $" Inflation over the year to {PriceTools.Date(inflation.Date)}: {PriceTools.Percent(inflation.Value)}.";
        }

        return Task.FromResult(text);
    }
}

/// <summary>The latest US money stock, M2, and its change over the last year.</summary>
public sealed class GetMoneySupplyTool(IMoneySupplyHistory money) : IAiTool
{
    public string Name => "get_money_supply";

    public string Description =>
        "Gets the latest US money supply (M2) and its change over the last year. Use it for questions about money supply or liquidity.";

    public IReadOnlyList<AiToolParameter> Parameters => [];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var history = money.UsdM2;
        if (history is null || history.Latest is not { } latest)
        {
            return Task.FromResult(FeedText.NoData("money supply"));
        }

        var points = history.Points.Select(point => (point.Date, point.Value)).ToList();
        var text = $"{history.Name} ({history.Code}) on {PriceTools.Date(latest.Date)}: {FeedText.Number(latest.Value)} {history.Unit}.";
        if (FeedText.YearOverYear(points) is { } change)
        {
            text += $" Change over the year: {PriceTools.Percent(change)}.";
        }

        return Task.FromResult(text);
    }
}

/// <summary>The latest total public debt of the US federal government and its change over the last year.</summary>
public sealed class GetNationalDebtTool(INationalDebtHistory debt) : IAiTool
{
    public string Name => "get_national_debt";

    public string Description =>
        "Gets the latest total public debt of the US federal government and its change over the last year. " +
        "Use it for questions about the national debt.";

    public IReadOnlyList<AiToolParameter> Parameters => [];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var history = debt.UsTotalDebt;
        if (history is null || history.Latest is not { } latest)
        {
            return Task.FromResult(FeedText.NoData("national debt"));
        }

        var points = history.Points.Select(point => (point.Date, point.Value)).ToList();
        var text = $"{history.Name} ({history.Code}) on {PriceTools.Date(latest.Date)}: {FeedText.Number(latest.Value)} {history.Unit}.";
        if (FeedText.YearOverYear(points) is { } change)
        {
            text += $" Change over the year: {PriceTools.Percent(change)}.";
        }

        return Task.FromResult(text);
    }
}

/// <summary>The latest yields of the US Treasury securities, one for each maturity.</summary>
public sealed class GetTreasuryYieldsTool(IRiskFreeRateHistory rates) : IAiTool
{
    public string Name => "get_treasury_yields";

    public string Description =>
        "Gets the latest yield of US Treasury securities for each maturity (1, 5, 10 and 20 years), in percent per year. " +
        "Use it for risk-free rate or government bond yield questions.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("years", "integer", "Only this maturity in years, such as 10. Leave out for every maturity.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var years = ToolArguments.GetInt(arguments, "years");
        var lines = rates.Benchmarks
            .Where(benchmark => (years is null || benchmark.Years == years) && benchmark.Latest is not null)
            .Select(benchmark => $"{benchmark.Years}-year US Treasury yield: {FeedText.Number(benchmark.Latest!.Yield, "0.00")}% " +
                                 $"on {PriceTools.Date(benchmark.Latest.Date)}.")
            .ToList();

        if (lines.Count > 0)
        {
            return Task.FromResult(string.Join(Environment.NewLine, lines));
        }

        var maturities = string.Join(", ", rates.Benchmarks.Select(benchmark => benchmark.Years));
        return Task.FromResult(years is null
            ? FeedText.NoData("Treasury yield")
            : $"There is no Treasury yield for {years} years. Available maturities: {maturities} years.");
    }
}

/// <summary>The announced central bank rate decisions from a date onward.</summary>
public sealed class GetRateDecisionsTool(IRateDecisionCalendar calendar, TimeProvider time) : IAiTool
{
    public string Name => "get_rate_decisions";

    public string Description =>
        "Lists the upcoming central bank policy rate decisions, in date order, from today or from a given date. " +
        "Use it for questions about when the Fed, ECB, Bank of England or SNB decides on rates.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("bank", "string", "Part of the central bank name, such as Federal Reserve or European Central Bank. Leave out for all.", Required: false),
        new("from_date", "string", "First day to list in yyyy-MM-dd format. Default today.", Required: false),
        new("limit", "integer", "How many decisions to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        var bank = FeedText.Text(arguments, "bank");
        var fromText = FeedText.Text(arguments, "from_date");
        DateOnly from;
        if (fromText is null)
        {
            from = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        }
        else if (!FeedText.TryDate(fromText, out from))
        {
            return Task.FromResult("'from_date' must be a date in yyyy-MM-dd format.");
        }

        var decisions = calendar.Decisions
            .Where(decision => decision.Date >= from
                               && (bank is null || decision.Bank.Name.Contains(bank, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (decisions.Count == 0)
        {
            return Task.FromResult(
                $"No rate decisions{(bank is null ? "" : $" of {bank}")} are in the calendar on or after {PriceTools.Date(from)}.");
        }

        var rows = decisions.Select(decision => $"{PriceTools.Date(decision.Date)}: {decision.Bank.Name}").ToList();
        return Task.FromResult(FeedText.Rows(rows, FeedText.Limit(arguments), "decisions"));
    }
}

/// <summary>Each country's risk-free rate: the yield of its 10-year government bond.</summary>
public sealed class GetCountryRiskFreeRatesTool(IRiskFreeRates rates) : IAiTool
{
    public string Name => "get_country_risk_free_rates";

    public string Description =>
        "Gets each country's risk-free rate: the yield of its 10-year government bond, in percent per year. " +
        "Give a country name or code to narrow the answer.";

    public IReadOnlyList<AiToolParameter> Parameters =>
    [
        new("country", "string", "Country name or ISO alpha-3 code, such as Switzerland or CHE. Leave out for all.", Required: false),
        new("limit", "integer", "How many countries to list, from 1 to 50. Default 10.", Required: false),
    ];

    public Task<string> InvokeAsync(IReadOnlyDictionary<string, JsonElement> arguments)
    {
        if (rates.Latest.Count == 0)
        {
            return Task.FromResult(FeedText.NoData("country risk-free rate"));
        }

        var country = FeedText.Text(arguments, "country");
        var rows = rates.Latest
            .Where(rate => FeedText.Matches(country, rate.Code, rate.Name))
            .Select(rate => $"{rate.Name} ({rate.Code}): {FeedText.Number(rate.YieldPercent, "0.00")}% on {PriceTools.Date(rate.Date)}")
            .ToList();

        return Task.FromResult(rows.Count == 0
            ? $"No country matches '{country}'."
            : FeedText.Rows(rows, FeedText.Limit(arguments), "countries"));
    }
}
