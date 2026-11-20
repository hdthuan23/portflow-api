using PortFlow.Billing;
using PortFlow.Shared.Domain;

namespace PortFlow.Tests.Billing;

public sealed class BillingCalculationTests
{
    [Fact]
    public void CalculatesEachLineAndSumsAmountsAndTax()
    {
        var (firstAuto, firstAmount, firstTax) = BillingMath.Calculate(10m, 650000m, 0m, 0.08m);
        var (secondAuto, secondAmount, secondTax) = BillingMath.Calculate(30m, 110000m, 0m, 0.08m);

        Assert.Equal((6500000m, 6500000m, 520000m), (firstAuto, firstAmount, firstTax));
        Assert.Equal((3300000m, 3300000m, 264000m), (secondAuto, secondAmount, secondTax));
        Assert.Equal((9800000m, 784000m, 10584000m), BillingMath.Totals([
            new LineRow { Amount = firstAmount, TaxAmount = firstTax },
            new LineRow { Amount = secondAmount, TaxAmount = secondTax }
        ]));
    }

    [Fact]
    public void RoundsMoneyAwayFromZeroAfterMultiplication()
    {
        var (auto, amount, tax) = BillingMath.Calculate(0.333m, 100.05m, 0m, 0.08m);
        Assert.Equal((33.32m, 33.32m, 2.67m), (auto, amount, tax));
    }

    [Theory]
    [InlineData(-1, 100, 0)]
    [InlineData(1, -100, 0)]
    [InlineData(1, 100, -0.01)]
    [InlineData(1.0001, 100, 0)]
    public void RejectsInvalidInput(decimal quantity, decimal price, decimal taxRate)
    {
        var error = Assert.Throws<DomainException>(() => BillingMath.Calculate(quantity, price, 0m, taxRate));
        Assert.Equal(BillingError.InvalidInput, error.Code);
    }
}
