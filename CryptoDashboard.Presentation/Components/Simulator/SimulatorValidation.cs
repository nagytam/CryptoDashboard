using CryptoDashboard.Application.Formatting;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Components;

/// <summary>The values of the simulator form that the validation reads, without the page or its state.</summary>
public sealed record SimulatorFieldValues(
    decimal Investment,
    decimal FeePercent,
    StrategyKind Strategy,
    int FastPeriod,
    int SlowPeriod,
    int RsiPeriod,
    decimal Oversold,
    decimal Overbought,
    bool FromUnreadable,
    bool ToUnreadable,
    DateOnly? From,
    DateOnly? To,
    DateOnly? FirstCandle,
    DateOnly? LatestCandle);

/// <summary>
/// The rules for the simulator's inputs. Each result maps an input's id to the message shown under it; an empty
/// result means the simulation can run.
/// </summary>
public static class SimulatorValidation
{
    public static Dictionary<string, string> FieldErrors(SimulatorFieldValues v)
    {
        var errors = new Dictionary<string, string>();

        if (v.Investment <= 0)
        {
            errors["sim-investment"] = T("Enter an amount above zero.");
        }

        if (v.FeePercent < 0 || v.FeePercent > 99)
        {
            errors["sim-fee"] = T("Enter a fee from 0 to 99.");
        }

        if (v.Strategy == StrategyKind.SmaCrossover)
        {
            if (v.FastPeriod < 1)
            {
                errors["sim-fast"] = T("Enter at least 1 day.");
            }

            if (v.SlowPeriod < 2)
            {
                errors["sim-slow"] = T("Enter at least 2 days.");
            }
            else if (v.FastPeriod >= 1 && v.FastPeriod >= v.SlowPeriod)
            {
                errors["sim-slow"] = T("The slow average must be longer than the fast average.");
            }
        }
        else if (v.Strategy == StrategyKind.RsiMeanReversion)
        {
            if (v.RsiPeriod < 2)
            {
                errors["sim-rsi-period"] = T("Enter at least 2 days.");
            }

            if (v.Oversold < 1 || v.Oversold > 99)
            {
                errors["sim-oversold"] = T("Enter a value from 1 to 99.");
            }

            if (v.Overbought < 1 || v.Overbought > 99)
            {
                errors["sim-overbought"] = T("Enter a value from 1 to 99.");
            }
            else if (!errors.ContainsKey("sim-oversold") && v.Oversold >= v.Overbought)
            {
                errors["sim-overbought"] = T("Sell above RSI must be higher than buy below RSI.");
            }
        }

        if (v.FromUnreadable)
        {
            errors["sim-from"] = T("Enter a complete date.");
        }

        if (v.ToUnreadable)
        {
            errors["sim-to"] = T("Enter a complete date.");
        }

        if (v.FirstCandle is { } first && v.LatestCandle is { } latest)
        {
            var rangeText = F("Choose a date from {0} to {1}.", PriceFormatting.Date(first), PriceFormatting.Date(latest));

            if (v.From is { } from && (from < first || from > latest))
            {
                errors.TryAdd("sim-from", rangeText);
            }

            if (v.To is { } to)
            {
                if (to < first || to > latest)
                {
                    errors.TryAdd("sim-to", rangeText);
                }
                else if (v.From is { } start && start > to)
                {
                    errors.TryAdd("sim-to", T("The To date is before the From date."));
                }
            }
        }

        return errors;
    }
}
