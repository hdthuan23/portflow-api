using PortFlow.Pricing.Domain;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;

namespace PortFlow.Pricing.Infrastructure;

public sealed class PricingConstraintErrorMapping : IConstraintErrorMapping
{
    public IReadOnlyDictionary<string, IErrorCode> Mappings { get; } = new Dictionary<string, IErrorCode>
    {
        ["service_group_code_key"] = PricingErrorCode.ServiceCodeDuplicate,
        ["service_code_key"] = PricingErrorCode.ServiceCodeDuplicate,
    };
}
