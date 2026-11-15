using NodaTime;

using PortFlow.Shared.Events;
namespace PortFlow.Customer.Api;

public interface ICustomerQuery
{
    Task<bool> ExistsAsync(Guid customerId, CancellationToken ct = default);
    Task<bool> IsActiveAsync(Guid customerId, CancellationToken ct = default);
    Task<CustomerSummary?> GetSummaryAsync(Guid customerId, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, CustomerSummary>> GetSummariesAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
}
public sealed record CustomerSummary(Guid Id, string Code, string Name, string TaxCode, string Status,
 Guid OwnerDepartmentId, string? Address, string? RepresentativeName, string? RepresentativePosition)
{
    public bool Active => Status == "ACTIVE";
}
public interface ICustomerOverviewContributor
{
    string Section { get; }
    string RequiredPermission { get; }
    Task<OverviewSection> ContributeAsync(Guid customerId, LocalDate today, CancellationToken ct = default);
}
public sealed record OverviewSection(object Data, IReadOnlyList<OverviewWarning> Warnings);
public sealed record OverviewWarning(string Code, string DocumentType, Guid DocumentId, string Reference, LocalDate DueDate, long DaysLeft);