using CryptoDashboard.Application.Formatting;
using CryptoDashboard.Application.Portfolio;
using CryptoDashboard.Domain.Portfolio;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Services;

/// <summary>The sentences for the rules of holdings, the import report and the alert conditions.</summary>
public static class PersonalText
{
    /// <summary>The coin without its quote currency: "BTCUSDT" gives "BTC".</summary>
    public static string Ticker(string symbol) => symbol.Replace("USDT", "");

    public static string Problem(HoldingProblem problem) => problem switch
    {
        HoldingProblem.SymbolMissing => T("Choose a coin."),
        HoldingProblem.AmountNotPositive => T("The amount must be more than zero."),
        HoldingProblem.CostPriceNegative => T("The cost price cannot be negative."),
        HoldingProblem.CurrencyInvalid => T("The currency must be a three-letter code, such as USD."),
        HoldingProblem.IsinInvalid => T("The ISIN must be 12 letters and digits, with a valid check digit."),
        HoldingProblem.StockExchangeTooLong => F("The stock exchange can be at most {0} characters.", HoldingRules.MaxLabelLength),
        HoldingProblem.InstituteTooLong => F("The institute can be at most {0} characters.", HoldingRules.MaxLabelLength),
        HoldingProblem.AccountTooLong => F("The account can be at most {0} characters.", HoldingRules.MaxLabelLength),
        HoldingProblem.NameMissing => T("Enter a name for the holding."),
        HoldingProblem.NameTooLong => F("The name can be at most {0} characters.", HoldingRules.MaxLabelLength),
        HoldingProblem.ManualPriceMissing => T("Enter the price of the holding."),
        HoldingProblem.ManualPriceNegative => T("The price cannot be negative."),
        _ => F("The note can be at most {0} characters.", HoldingRules.MaxNoteLength),
    };

    /// <summary>One rejected part of an import, in words. Holding numbers start at 1.</summary>
    public static string Issue(ImportIssue issue) => issue.Problem switch
    {
        ImportProblem.MalformedXml => F("The file is not well-formed XML: {0}", issue.Detail),
        ImportProblem.WrongRoot => F("The file must start with a holdings element, not '{0}'.", issue.Detail),
        ImportProblem.UnknownElement => F("The element '{0}' is not a holding and was skipped.", issue.Detail),
        ImportProblem.MissingAttribute => F("Holding {0}: the attribute '{1}' is missing.", issue.Position, issue.Detail),
        ImportProblem.InvalidNumber => F("Holding {0}: '{1}' is not a number.", issue.Position, issue.Detail),
        ImportProblem.InvalidDate => F("Holding {0}: '{1}' is not a date in the form yyyy-MM-dd.", issue.Position, issue.Detail),
        ImportProblem.UnknownSymbol => F("Holding {0}: '{1}' is not a coin or stock with price history.", issue.Position, issue.Detail),
        ImportProblem.UnknownKind => F("Holding {0}: '{1}' is not an asset type; use coin, stock or fund.", issue.Position, issue.Detail),
        ImportProblem.AmountNotPositive => F("Holding {0}: the amount must be more than zero.", issue.Position),
        ImportProblem.CostPriceNegative => F("Holding {0}: the cost price cannot be negative.", issue.Position),
        ImportProblem.CurrencyInvalid => F("Holding {0}: '{1}' is not a three-letter currency code.", issue.Position, issue.Detail),
        ImportProblem.IsinInvalid => F("Holding {0}: '{1}' is not a valid ISIN.", issue.Position, issue.Detail),
        ImportProblem.StockExchangeTooLong => F("Holding {0}: the stock exchange can be at most {1} characters.", issue.Position, HoldingRules.MaxLabelLength),
        ImportProblem.ManualPriceNegative => F("Holding {0}: the price cannot be negative.", issue.Position),
        ImportProblem.NameTooLong => F("Holding {0}: the name can be at most {1} characters.", issue.Position, HoldingRules.MaxLabelLength),
        ImportProblem.InstituteTooLong => F("Holding {0}: the institute can be at most {1} characters.", issue.Position, HoldingRules.MaxLabelLength),
        ImportProblem.AccountTooLong => F("Holding {0}: the account can be at most {1} characters.", issue.Position, HoldingRules.MaxLabelLength),
        ImportProblem.MissingColumn => F("The column '{0}' is missing from the file.", issue.Detail),
        ImportProblem.NotThisFormat => F("The file is not a {0} file.", issue.Detail),
        ImportProblem.UnsupportedType => F("The '{0}' records are not holdings and were skipped.", issue.Detail),
        ImportProblem.UnsupportedAction => F("Holding {0}: the '{1}' action is not supported; only buys are imported.", issue.Position, issue.Detail),
        _ => F("Holding {0}: the note can be at most {1} characters.", issue.Position, HoldingRules.MaxNoteLength),
    };

    /// <summary>A portfolio alert's condition, for example "Above 10,000.00 USD" or "Below 5% from 9,000.00 USD".</summary>
    public static string PortfolioCondition(CryptoDashboard.Domain.Alerts.PortfolioAlert alert)
    {
        var direction = alert.Direction == CryptoDashboard.Domain.Alerts.AlertDirection.Above ? T("Above") : T("Below");
        var level = CryptoDashboard.Domain.Alerts.PortfolioAlerts.Level(alert) ?? alert.Threshold;
        if (alert.Unit == CryptoDashboard.Domain.Alerts.AlertUnit.Percent && alert.ReferenceValue is { } reference)
        {
            return F("{0} {1} USD, {2}% from {3} USD", direction, PriceFormatting.Price(level),
                alert.Threshold.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                PriceFormatting.Price(reference));
        }

        return F("{0} {1} USD", direction, PriceFormatting.Price(level));
    }

    /// <summary>
    /// A price alert's condition, for example "Above 100,000.00 USD", or for a percentage alert
    /// "Above 65,100.00 USD, 5% from 62,000.00 USD".
    /// </summary>
    public static string Condition(CryptoDashboard.Domain.Alerts.PriceAlert alert)
    {
        var direction = alert.Direction == CryptoDashboard.Domain.Alerts.AlertDirection.Above ? T("Above") : T("Below");
        var level = CryptoDashboard.Domain.Alerts.PriceAlerts.Level(alert) ?? alert.Threshold;
        if (alert.Unit == CryptoDashboard.Domain.Alerts.AlertUnit.Percent && alert.ReferencePrice is { } reference)
        {
            return F("{0} {1} USD, {2}% from {3} USD", direction, PriceFormatting.Price(level),
                alert.Threshold.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                PriceFormatting.Price(reference));
        }

        return F("{0} {1} USD", direction, PriceFormatting.Price(level));
    }
}
