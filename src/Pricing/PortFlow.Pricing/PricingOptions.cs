namespace PortFlow.Pricing;

public sealed class PricingOptions
{
    public IReadOnlyList<string> Priority { get; set; } =
        ["CONTRACT", "CUSTOMER", "SERVICE_GROUP", "GLOBAL"];
}
