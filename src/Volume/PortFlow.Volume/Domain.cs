using PortFlow.Shared.Domain;

namespace PortFlow.Volume;

public enum PeriodStatus { OPEN, LOCKED, REOPENED }
public enum VolumeRecordStatus { PENDING_RECONCILE, CONFIRMED }
public enum VolumeRecordSource { MANUAL, IMPORT, API }

public sealed class VolumePeriod : AggregateRoot<Guid>
{
    private VolumePeriod() { }
    public VolumePeriod(Guid id, Guid contractId, Guid customerId, DateOnly from, DateOnly to, Guid? actor)
    {
        if (from > to) throw new ArgumentException("period_from must be <= period_to");
        Id = id; ContractId = contractId; CustomerId = customerId; PeriodFrom = from; PeriodTo = to;
        Status = PeriodStatus.OPEN; CreatedBy = actor;
    }
    public Guid ContractId { get; private set; }
    public Guid CustomerId { get; private set; }
    public DateOnly PeriodFrom { get; private set; }
    public DateOnly PeriodTo { get; private set; }
    public PeriodStatus Status { get; private set; }
    public int LockSeq { get; private set; }
    public DateTimeOffset? LockedAt { get; private set; }
    public Guid? LockedBy { get; private set; }
    public int ReopenCount { get; private set; }
    public string? LastReopenReason { get; private set; }
    public Guid? CreatedBy { get; private set; }
    public bool CanEdit => Status is PeriodStatus.OPEN or PeriodStatus.REOPENED;
    public void Lock(Guid actor, DateTimeOffset now, bool hasPending)
    {
        if (!CanEdit) throw new InvalidOperationException("VOL_PERIOD_LOCKED");
        if (hasPending) throw new InvalidOperationException("VOL_PENDING_RECORDS");
        Status = PeriodStatus.LOCKED; LockSeq++; LockedAt = now; LockedBy = actor;
    }
    public void Reopen(Guid actor, string reason, bool hasHold)
    {
        if (Status != PeriodStatus.LOCKED) throw new InvalidOperationException("VOL_PERIOD_NOT_LOCKED");
        if (hasHold) throw new InvalidOperationException("VOL_REOPEN_BLOCKED_BY_HOLD");
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("reason is required");
        Status = PeriodStatus.REOPENED; ReopenCount++; LastReopenReason = reason;
    }
}

public sealed class VolumeRecord
{
    private VolumeRecord() { }
    public VolumeRecord(Guid id, Guid periodId, string serviceCode, DateOnly occurredOn, decimal quantity,
        string uom, VolumeRecordSource source, Guid? importBatchId, string? reference, VolumeRecordStatus status, string? note)
    {
        if (quantity <= 0) throw new ArgumentException("quantity must be positive");
        Id = id; PeriodId = periodId; ServiceCode = serviceCode; OccurredOn = occurredOn; Quantity = quantity;
        Uom = uom; Source = source; ImportBatchId = importBatchId; Reference = reference; Status = status; Note = note;
    }
    public Guid Id { get; private set; }
    public Guid PeriodId { get; private set; }
    public string ServiceCode { get; private set; } = "";
    public DateOnly OccurredOn { get; private set; }
    public decimal Quantity { get; private set; }
    public string Uom { get; private set; } = "";
    public VolumeRecordSource Source { get; private set; }
    public Guid? ImportBatchId { get; private set; }
    public string? Reference { get; private set; }
    public VolumeRecordStatus Status { get; private set; }
    public string? Note { get; private set; }
    public long Version { get; private set; }
    public void Confirm() => Status = VolumeRecordStatus.CONFIRMED;
}

public sealed class BillingHold
{
    private BillingHold() { }
    public BillingHold(Guid id, Guid periodId, Guid sheetId, int lockSeq) { Id=id; PeriodId=periodId; SheetId=sheetId; LockSeq=lockSeq; AcquiredAt=DateTimeOffset.UtcNow; }
    public Guid Id { get; private set; } public Guid PeriodId { get; private set; } public Guid SheetId { get; private set; }
    public int LockSeq { get; private set; } public DateTimeOffset AcquiredAt { get; private set; } public DateTimeOffset? ReleasedAt { get; private set; }
    public void Release() => ReleasedAt = DateTimeOffset.UtcNow;
}

public interface IServiceCatalogQuery { Task<bool> ExistsAsync(string serviceCode, CancellationToken ct); }
public sealed class DevServiceCatalogQuery : IServiceCatalogQuery { public Task<bool> ExistsAsync(string serviceCode, CancellationToken ct) => Task.FromResult(!string.IsNullOrWhiteSpace(serviceCode)); }
