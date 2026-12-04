namespace CryptoDashboard.Domain.Payments;

/// <summary>What the payments cost in one payment option: per payment, per year, and as a share of the money paid.</summary>
/// <param name="PerPaymentChf">The cost of one payment in francs.</param>
/// <param name="PerYearChf">The cost of all payments in a year, including the annual fee, in francs.</param>
/// <param name="EffectivePercent">The yearly cost as a percentage of the amount paid in the year; 0 when nothing is paid.</param>
public sealed record PaymentCost(decimal PerPaymentChf, decimal PerYearChf, decimal EffectivePercent);

/// <summary>The cost of a series of payments in one payment option.</summary>
public static class PaymentCostCalculator
{
    /// <summary>
    /// The cost of paying <paramref name="amountChf"/> <paramref name="paymentsPerYear"/> times a year with the given fees.
    /// Throws <see cref="ArgumentOutOfRangeException"/> for a negative amount, count or fee.
    /// </summary>
    public static PaymentCost Calculate(PaymentFees fees, decimal amountChf, int paymentsPerYear, bool foreign)
    {
        ArgumentNullException.ThrowIfNull(fees);
        if (amountChf < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(amountChf), "The amount cannot be negative.");
        }

        if (paymentsPerYear < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(paymentsPerYear), "The number of payments cannot be negative.");
        }

        if (fees.FixedChf < 0m || fees.PercentOfAmount < 0m || fees.ForeignPercent < 0m || fees.AnnualChf < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(fees), "A fee cannot be negative.");
        }

        var percent = fees.PercentOfAmount + (foreign ? fees.ForeignPercent : 0m);
        var perPayment = fees.FixedChf + amountChf * percent / 100m;
        var perYear = perPayment * paymentsPerYear + fees.AnnualChf;
        var paidPerYear = amountChf * paymentsPerYear;
        var effective = paidPerYear > 0m ? perYear / paidPerYear * 100m : 0m;

        return new PaymentCost(perPayment, perYear, effective);
    }
}
