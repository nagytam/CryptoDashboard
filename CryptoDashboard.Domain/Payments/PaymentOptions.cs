namespace CryptoDashboard.Domain.Payments;

/// <summary>
/// What a payment costs the person who pays, in one payment option. <see cref="FixedChf"/> is charged per payment,
/// <see cref="PercentOfAmount"/> is a percentage of the amount paid, <see cref="ForeignPercent"/> is added to that
/// percentage when the payment is abroad or in a foreign currency, and <see cref="AnnualChf"/> is charged once a year.
/// All amounts are in francs and all percentages are of the amount paid.
/// </summary>
public sealed record PaymentFees(
    decimal FixedChf,
    decimal PercentOfAmount,
    decimal ForeignPercent,
    decimal AnnualChf)
{
    public static readonly PaymentFees Free = new(0m, 0m, 0m, 0m);
}

/// <summary>
/// A payment option the page compares. <see cref="Typical"/> holds the fees the calculator starts with. <see cref="Name"/>
/// is the English name, which is also the key of its translation.
/// </summary>
public sealed record PaymentOption(string Name, PaymentFees Typical);

/// <summary>
/// The payment options the page compares, with the fees they usually charge the payer. The fees are a starting point:
/// banks and card issuers set their own prices, and the calculator lets the user enter theirs.
/// </summary>
public static class PaymentOptions
{
    /// <summary>When the fees were last checked against the sources the page links to.</summary>
    public static readonly DateOnly AsOf = new(2026, 12, 4);

    public static readonly PaymentOption CreditCard = new("Credit card", new PaymentFees(0m, 0m, 2m, 0m));

    public static readonly PaymentOption TwintPayment = new("TWINT", PaymentFees.Free);

    public static readonly PaymentOption SepaTransfer = new("SEPA transfer in euro", PaymentFees.Free);

    public static readonly PaymentOption InternationalTransfer = new("International transfer", new PaymentFees(2m, 0m, 0m, 0m));

    public static readonly IReadOnlyList<PaymentOption> All = [CreditCard, TwintPayment, SepaTransfer, InternationalTransfer];
}
