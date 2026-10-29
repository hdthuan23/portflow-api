using Microsoft.EntityFrameworkCore;
using PortFlow.Shared.Persistence;

namespace PortFlow.Volume;

public sealed record CreatePeriodRequest(Guid ContractId, Guid CustomerId, DateOnly PeriodFrom, DateOnly PeriodTo);
public sealed record RecordRequest(string ServiceCode, DateOnly OccurredOn, decimal Quantity, string Uom, VolumeRecordSource Source = VolumeRecordSource.MANUAL, Guid? ImportBatchId = null, string? Reference = null, VolumeRecordStatus Status = VolumeRecordStatus.CONFIRMED, string? Note = null);
public sealed record PeriodResponse(Guid Id, Guid ContractId, Guid CustomerId, DateOnly PeriodFrom, DateOnly PeriodTo, PeriodStatus Status, int LockSeq);
public sealed record BatchResult(int Inserted, int Updated);
public interface IVolumePeriodGuard
{
    Task AcquireHoldAsync(Guid periodId, Guid sheetId, int expectedLockSeq, CancellationToken ct = default);
    Task ReleaseHoldAsync(Guid periodId, Guid sheetId, CancellationToken ct = default);
}

public sealed class VolumeService(VolumeDbContext db, ITransactionRunner tx, IServiceCatalogQuery catalog) : IVolumePeriodGuard
{
    public Task<PeriodResponse> CreateAsync(CreatePeriodRequest request, Guid? actor, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var period = new VolumePeriod(Guid.NewGuid(), request.ContractId, request.CustomerId, request.PeriodFrom, request.PeriodTo, actor);
        db.Periods.Add(period); await db.SaveChangesAsync(token); return Map(period)!;
    }, ct);

    public async Task<PeriodResponse?> GetAsync(Guid id, CancellationToken ct) =>
        Map(await db.Periods.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct));

    public Task<BatchResult> AddRecordsAsync(Guid periodId, IReadOnlyList<RecordRequest> requests, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var period = await db.Periods.SingleOrDefaultAsync(x => x.Id == periodId, token) ?? throw new KeyNotFoundException();
        if (!period.CanEdit) throw new InvalidOperationException("VOL_PERIOD_LOCKED");
        var inserted = 0; var updated = 0;
        foreach (var r in requests)
        {
            if (r.OccurredOn < period.PeriodFrom || r.OccurredOn > period.PeriodTo) throw new ArgumentException("VOL_DATE_OUT_OF_PERIOD");
            if (!await catalog.ExistsAsync(r.ServiceCode, token)) throw new ArgumentException("VOL_SERVICE_NOT_FOUND");
            var existing = r.Reference is null ? null : await db.Records.SingleOrDefaultAsync(x => x.PeriodId == periodId && x.Source == r.Source && x.Reference == r.Reference, token);
            if (existing is not null) { updated++; continue; }
            db.Records.Add(new VolumeRecord(Guid.NewGuid(), periodId, r.ServiceCode, r.OccurredOn, r.Quantity, r.Uom, r.Source, r.ImportBatchId, r.Reference, r.Status, r.Note)); inserted++;
        }
        await db.SaveChangesAsync(token); return new BatchResult(inserted, updated);
    }, ct);

    public Task<PeriodResponse> LockAsync(Guid id, Guid actor, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var p = await db.Periods.SingleOrDefaultAsync(x => x.Id == id, token) ?? throw new KeyNotFoundException();
        p.Lock(actor, DateTimeOffset.UtcNow, await db.Records.AnyAsync(x => x.PeriodId == id && x.Status == VolumeRecordStatus.PENDING_RECONCILE, token));
        await db.SaveChangesAsync(token); return Map(p)!;
    }, ct);

    public Task<PeriodResponse> ReopenAsync(Guid id, Guid actor, string reason, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var p = await db.Periods.SingleOrDefaultAsync(x => x.Id == id, token) ?? throw new KeyNotFoundException();
        p.Reopen(actor, reason, await db.Holds.AnyAsync(x => x.PeriodId == id && x.ReleasedAt == null, token));
        await db.SaveChangesAsync(token); return Map(p)!;
    }, ct);

    public Task AcquireHoldAsync(Guid periodId, Guid sheetId, int expectedLockSeq, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var p = await db.Periods.SingleOrDefaultAsync(x => x.Id == periodId, token) ?? throw new KeyNotFoundException();
        if (p.Status != PeriodStatus.LOCKED) throw new InvalidOperationException("VOL_PERIOD_NOT_LOCKED");
        if (p.LockSeq != expectedLockSeq) throw new InvalidOperationException("VOL_PERIOD_CHANGED_SINCE_CALC");
        if (!await db.Holds.AnyAsync(x => x.PeriodId == periodId && x.SheetId == sheetId && x.ReleasedAt == null, token))
            db.Holds.Add(new BillingHold(Guid.NewGuid(), periodId, sheetId, p.LockSeq));
        await db.SaveChangesAsync(token);
    }, ct);

    public Task ReleaseHoldAsync(Guid periodId, Guid sheetId, CancellationToken ct = default) => tx.ExecuteAsync(async token =>
    {
        var hold = await db.Holds.SingleOrDefaultAsync(x => x.PeriodId == periodId && x.SheetId == sheetId && x.ReleasedAt == null, token);
        if (hold is null) return;
        hold.Release();
        await db.SaveChangesAsync(token);
    }, ct);

    private static PeriodResponse? Map(VolumePeriod? p) => p is null ? null : new(p.Id, p.ContractId, p.CustomerId, p.PeriodFrom, p.PeriodTo, p.Status, p.LockSeq);
}
