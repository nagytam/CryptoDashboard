using CryptoDashboard.Domain.Payments;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CryptoDashboard.Domain.Tests;

[TestClass]
public class PaymentCostCalculatorTests
{
    [TestMethod]
    public void Calculate_FreeOption_CostsNothing()
    {
        var cost = PaymentCostCalculator.Calculate(PaymentFees.Free, 500m, 12, foreign: true);

        Assert.AreEqual(0m, cost.PerPaymentChf);
        Assert.AreEqual(0m, cost.PerYearChf);
        Assert.AreEqual(0m, cost.EffectivePercent);
    }

    [TestMethod]
    public void Calculate_PercentFee_IsTakenOfEachPayment()
    {
        var fees = new PaymentFees(0m, 1.3m, 0m, 0m);

        var cost = PaymentCostCalculator.Calculate(fees, 200m, 10, foreign: false);

        Assert.AreEqual(2.6m, cost.PerPaymentChf);
        Assert.AreEqual(26m, cost.PerYearChf);
        Assert.AreEqual(1.3m, cost.EffectivePercent);
    }

    [TestMethod]
    public void Calculate_FixedFee_DoesNotDependOnTheAmount()
    {
        var fees = new PaymentFees(2m, 0m, 0m, 0m);

        var small = PaymentCostCalculator.Calculate(fees, 10m, 4, foreign: false);
        var large = PaymentCostCalculator.Calculate(fees, 1000m, 4, foreign: false);

        Assert.AreEqual(2m, small.PerPaymentChf);
        Assert.AreEqual(2m, large.PerPaymentChf);
        Assert.AreEqual(8m, large.PerYearChf);
        Assert.AreEqual(20m, small.EffectivePercent);
        Assert.AreEqual(0.2m, large.EffectivePercent);
    }

    [TestMethod]
    public void Calculate_ForeignPercent_AppliesOnlyToForeignPayments()
    {
        var fees = new PaymentFees(0m, 0m, 2m, 0m);

        var domestic = PaymentCostCalculator.Calculate(fees, 1000m, 1, foreign: false);
        var abroad = PaymentCostCalculator.Calculate(fees, 1000m, 1, foreign: true);

        Assert.AreEqual(0m, domestic.PerYearChf);
        Assert.AreEqual(20m, abroad.PerYearChf);
        Assert.AreEqual(2m, abroad.EffectivePercent);
    }

    [TestMethod]
    public void Calculate_AnnualFee_IsAddedOnceToTheYear()
    {
        var fees = new PaymentFees(0m, 0m, 0m, 90m);

        var cost = PaymentCostCalculator.Calculate(fees, 100m, 6, foreign: false);

        Assert.AreEqual(0m, cost.PerPaymentChf);
        Assert.AreEqual(90m, cost.PerYearChf);
        Assert.AreEqual(15m, cost.EffectivePercent);
    }

    [TestMethod]
    public void Calculate_NoPaymentsOrNoAmount_HasNoEffectivePercent()
    {
        var fees = new PaymentFees(1m, 1m, 0m, 0m);

        Assert.AreEqual(0m, PaymentCostCalculator.Calculate(fees, 100m, 0, foreign: false).EffectivePercent);
        Assert.AreEqual(0m, PaymentCostCalculator.Calculate(fees, 0m, 5, foreign: false).EffectivePercent);
    }

    [TestMethod]
    public void Calculate_NegativeInput_IsRejected()
    {
        var fees = PaymentFees.Free;

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PaymentCostCalculator.Calculate(fees, -1m, 1, false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => PaymentCostCalculator.Calculate(fees, 1m, -1, false));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            PaymentCostCalculator.Calculate(new PaymentFees(-1m, 0m, 0m, 0m), 1m, 1, false));
    }

    [TestMethod]
    public void PaymentOptions_Catalog_ListsTheTwelveOptionsWithNonNegativeFees()
    {
        Assert.AreEqual(12, PaymentOptions.All.Count);
        foreach (var option in PaymentOptions.All)
        {
            Assert.IsTrue(option.Typical.FixedChf >= 0m && option.Typical.PercentOfAmount >= 0m, option.Name);
            Assert.IsTrue(option.Typical.ForeignPercent >= 0m && option.Typical.AnnualChf >= 0m, option.Name);
        }
    }

    [TestMethod]
    public void PaymentOptions_UbsMastercardExcellence_CostsTheListedYearlyPrice()
    {
        var cost = PaymentCostCalculator.Calculate(PaymentOptions.UbsMastercardExcellence.Typical, 1000m, 1, foreign: true);

        Assert.AreEqual(2017.5m, cost.PerYearChf);
    }

    [TestMethod]
    public void PaymentOptions_UbsPlatinum_CostsTheListedYearlyFeeWithoutPayments()
    {
        var cost = PaymentCostCalculator.Calculate(PaymentOptions.UbsPlatinum.Typical, 1000m, 0, foreign: true);

        Assert.AreEqual(500m, cost.PerYearChf);
    }
}
