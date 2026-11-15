using Microsoft.Extensions.Logging;
using NodaTime;
using PortFlow.Contract.Domain;
using PortFlow.Contract.Infrastructure;
using PortFlow.Customer.Api;
using PortFlow.Customer.Api.Events;
using PortFlow.Identity.Api;
using PortFlow.Shared.Attachment;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Events;
using PortFlow.Shared.Security;

namespace PortFlow.Contract.Application;
public sealed class ContractAttachmentPolicy(ContractAccess access, ICurrentUserProvider users) : IAttachmentAccessPolicy
{
    public string EntityType => "CONTRACT";

    public async Task CheckCanUploadAsync(Guid id, CancellationToken ct)
    {
        var c = await access.ContractForUpdateAsync(users.Current(), id, ct);
        if (!users.Current().Permissions.Contains("Contract.Update"))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Missing permission Contract.Update");
        if (!c.Status.Editable())
            throw new DomainException(ContractErrorCode.CTR_NOT_EDITABLE);
    }

    public async Task CheckCanViewAsync(Guid id, CancellationToken ct)
    {
        await access.ContractAsync(users.Current(), id, ct);
        if (!users.Current().Permissions.Contains(Permission.CONTRACT_READ))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Missing permission Contract.Read");
    }
}

public sealed class AddendumAttachmentPolicy(ContractAccess access, ICurrentUserProvider users) : IAttachmentAccessPolicy
{
    public string EntityType => "ADDENDUM";

    public async Task CheckCanUploadAsync(Guid id, CancellationToken ct)
    {
        var a = await access.AddendumForUpdateAsync(users.Current(), id, ct);
        if (!users.Current().Permissions.Contains("Addendum.Create"))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Missing permission Addendum.Create");
        if (!a.Status.Editable())
            throw new DomainException(AddendumErrorCode.ADD_NOT_EDITABLE);
    }

    public async Task CheckCanViewAsync(Guid id, CancellationToken ct)
    {
        await access.AddendumAsync(users.Current(), id, ct);
        if (!users.Current().Permissions.Contains(Permission.CONTRACT_READ))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Missing permission Contract.Read");
    }
}

public sealed class CustomerSuspendedListener(ContractReadRepository reads, ILogger<CustomerSuspendedListener> log) : IDomainEventListener<CustomerSuspended>
{
    public async Task HandleAsync(CustomerSuspended e, CancellationToken ct)
    {
        var drafts = (await reads.ListByCustomerAsync(e.CustomerId, 1000, ct)).Count(c => c.Status is "DRAFT" or "REVISION_REQUESTED");
        if (drafts > 0)
            log.LogWarning("Customer {Code} suspended: {Drafts} draft contract(s) can no longer be submitted", e.Code, drafts);
    }
}

public sealed class ContractOverviewContributor(ContractReadRepository reads) : ICustomerOverviewContributor
{
    public string Section => "contracts";
    public string RequiredPermission => "Contract.Read";

    public async Task<OverviewSection> ContributeAsync(Guid id, LocalDate today, CancellationToken ct = default)
    {
        var counts = await reads.CountByStatusAsync(id, ct);
        var latest = await reads.ListByCustomerAsync(id, 10, ct);
        var warnings = (await reads.ListExpiringAsync(today.PlusDays(31), id, ct)).Select(c => new OverviewWarning("CONTRACT_EXPIRING", "CONTRACT", c.Id, c.Number, c.EffectiveTo, Period.DaysBetween(today, c.EffectiveTo))).ToList();
        return new(new ContractsOverview(counts.Values.Sum(), counts, latest), warnings);
    }

    public sealed record ContractsOverview(long Total, IReadOnlyDictionary<string, long> ByStatus, IReadOnlyList<PortFlow.Contract.Api.ContractSummary> Items);
}
