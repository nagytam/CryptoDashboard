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

    /// <summary>
    /// UBS Visa and Mastercard Classic/Standard without a UBS Banking package: CHF 100 a year (CHF 50 in the first year),
    /// a 1.75 percent processing fee on foreign-currency payments, and the same surcharge on Swiss-franc payments abroad.
    /// </summary>
    public static readonly PaymentOption UbsClassic = new("UBS Classic credit card", new PaymentFees(0m, 0m, 1.75m, 100m));

    /// <summary>UBS Visa and Mastercard Gold without a UBS Banking package: CHF 200 a year (CHF 100 in the first year).</summary>
    public static readonly PaymentOption UbsGold = new("UBS Gold credit card", new PaymentFees(0m, 0m, 1.75m, 200m));

    /// <summary>UBS Visa and Mastercard Platinum without a UBS Banking package: CHF 500 a year (CHF 250 in the first year).</summary>
    public static readonly PaymentOption UbsPlatinum = new("UBS Platinum credit card", new PaymentFees(0m, 0m, 1.75m, 500m));

    /// <summary>
    /// The UBS key4 standard card without a UBS Banking package: CHF 200 a year (CHF 100 in the first year), and the
    /// Mastercard exchange rate plus 0.5 percent. The brochure charges no extra fee on Swiss-franc payments abroad; the
    /// calculator applies the 0.5 percent to them too, a small overstatement.
    /// </summary>
    public static readonly PaymentOption UbsKey4Standard = new("UBS key4 standard", new PaymentFees(0m, 0m, 0.5m, 200m));

    /// <summary>The UBS key4 premium card without a UBS Banking package: CHF 300 a year (CHF 150 in the first year).</summary>
    public static readonly PaymentOption UbsKey4Premium = new("UBS key4 premium", new PaymentFees(0m, 0m, 0.5m, 300m));

    /// <summary>The UBS Mastercard Excellence card: a 1.75 percent processing surcharge and a price of CHF 2000 per year.</summary>
    public static readonly PaymentOption UbsMastercardExcellence = new("UBS Mastercard Excellence", new PaymentFees(0m, 0m, 1.75m, 2000m));

    /// <summary>
    /// The Migros Bank Visa Free card: no annual fee for the main or additional cards, and no surcharge on purchases abroad or in
    /// foreign currencies. Cash withdrawals are not part of the calculator.
    /// </summary>
    public static readonly PaymentOption MigrosVisaFree = new("Migros Bank Visa Free", PaymentFees.Free);

    /// <summary>
    /// The Migros Bank Gold card: CHF 200 a year (waived for premium clients who give up the bonus programme), and a 1.75 percent
    /// fee on purchases abroad and in foreign currencies.
    /// </summary>
    public static readonly PaymentOption MigrosGold = new("Migros Bank Gold", new PaymentFees(0m, 0m, 1.75m, 200m));

    public static readonly IReadOnlyList<PaymentOption> All =
        [CreditCard, UbsClassic, UbsGold, UbsPlatinum, UbsKey4Standard, UbsKey4Premium, UbsMastercardExcellence, MigrosVisaFree, MigrosGold, TwintPayment, SepaTransfer, InternationalTransfer];
}
