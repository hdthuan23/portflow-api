using NodaTime;

namespace PortFlow.Contract.Api;

public sealed record ContractReminderCandidate(Guid ContractId, string Number, Guid CustomerId,
    LocalDate EffectiveTo, int DaysLeft, Guid OwnerId, Guid OwnerDepartmentId);

public sealed record ContractReminderCandidatesPage(IReadOnlyList<ContractReminderCandidate> Items, Guid? NextCursor);

public partial interface IContractQuery
{
    /// <summary>
    /// Internal cross-module query for F11 (not an HTTP/user-scoped list). Read-only; does not mark or publish reminders.
    /// Expiration bounds are inclusive, intersected with businessDate+1 through businessDate+30.
    /// Only currently ACTIVE, verified effective contracts without an overdue approved extension are returned.
    /// Use the same businessDate and bounds for all pages. Cursor is exclusive, ordered by PostgreSQL contract UUID ascending.
    /// Limit must be 1..100. NextCursor is null when there is no further item in this query's current result.
    /// This is a live scan, not a snapshot or a delivery guarantee: revalidate before publishing and rescan from null next run.
    /// </summary>
    Task<ContractReminderCandidatesPage> GetReminderCandidatesAsync(LocalDate businessDate,
        LocalDate effectiveToFromInclusive, LocalDate effectiveToToInclusive,
        Guid? afterContractId = null, int limit = 100, CancellationToken ct = default);

    /// <summary>
    /// Locks the parent contract in the caller's active Shared transaction and returns its latest eligible candidate,
    /// or null if missing or ineligible. Uses the same eligibility rules as the paged scan.
    /// The lock lasts until the caller commits or rolls back.
    /// </summary>
    Task<ContractReminderCandidate?> RevalidateReminderCandidateForUpdateAsync(Guid contractId,
        LocalDate businessDate, CancellationToken ct = default);
}
