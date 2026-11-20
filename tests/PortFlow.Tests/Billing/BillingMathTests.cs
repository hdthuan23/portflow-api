using PortFlow.Billing;
using PortFlow.Shared.Domain;

namespace PortFlow.Tests.Billing;

public class BillingMathTests
{
    [Fact]
    public void CalculatesPriceAndTaxPerLineWithDecimalRounding()
    {
        var (auto, amount, tax) = BillingMath.Calculate(3.333m, 1250000m, -100000m, 0.08m);
        Assert.Equal(4166250m, auto);
        Assert.Equal(4066250m, amount);
        Assert.Equal(325300m, tax);
    }

    [Fact]
    public void RejectsManualReductionThatMakesLineNegative()
    {
        var error = Assert.Throws<DomainException>(() => BillingMath.Calculate(1m, 100000m, -100001m, 0m));
        Assert.Equal(BillingError.NegativeTotal, error.Code);
    }

    [Fact]
    public void SumsCalculatedLinesWithoutDoubleRounding()
    {
        var lines = new[]
        {
            new LineRow { Amount = 1000000m, TaxAmount = 80000m },
            new LineRow { Amount = 200000m, TaxAmount = 16000m }
        };
        Assert.Equal((1200000m, 96000m, 1296000m), BillingMath.Totals(lines));
    }
}
