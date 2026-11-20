using PortFlow.Shared.Domain;

namespace PortFlow.Contract.Domain;

public static class ContractSubmitValidator
{
    public static void Validate(Contract c, bool customerActive, int attachmentCount, IReadOnlySet<string> unknownServices, bool enforceDefaultContent = true)
    {
        if (!customerActive)
            throw new DomainException(ContractErrorCode.CTR_CUSTOMER_NOT_ACTIVE, "Customer does not exist or is suspended – new contracts cannot be submitted (FR-C03)");
        if (c.EffectiveFrom > c.EffectiveTo)
            throw new DomainException(ContractErrorCode.CTR_INVALID_DATE_RANGE);
        if (unknownServices.Count > 0)
            throw new DomainException(ContractErrorCode.CTR_UNKNOWN_SERVICE, "Service codes not in the catalog or discontinued: " + string.Join(", ", unknownServices));
        if (c.Services.Count == 0)
            throw new DomainException(ContractErrorCode.CTR_REQUIRED_CONTENT_MISSING, "Required content is missing for submission", new Dictionary<string, object?> { ["errors"] = new[] { new { field = "services", code = "REQUIRED", message = "At least one service is required" } } });
        if (enforceDefaultContent && attachmentCount == 0 && string.IsNullOrWhiteSpace(c.ServiceTerms))
            throw new DomainException(ContractErrorCode.CTR_ATTACHMENT_REQUIRED, "At least one attachment or service terms are required");
    }
}