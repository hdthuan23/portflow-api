using NodaTime;
using PortFlow.Pricing.Api;
using PortFlow.Volume;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Id;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Web;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Identity.Api;
using PortFlow.Workflow.Api;
using PortFlow.ESign.Api;
using PortFlow.Audit;
using PortFlow.Shared.Security;
using PortFlow.Shared.Events;

namespace PortFlow.Billing;

public sealed class BillingService(BillingStore store, ITransactionRunner tx,
    IVolumeQuery volume, IPricingResolver pricing, IPricingSnapshotService snapshots,
    PortFlow.Pricing.Api.IServiceCatalogQuery catalog, IServiceProvider services,
    IVolumePeriodGuard holds, ICurrentUserProvider users, IAuditAppender audit,
    IDocumentTypeQuery documentTypes, DomainEventPublisher events, EventMetadataFactory metadata)
{
    public Task<PageResponse<SheetRow>> ListAsync(string? status, int page, int size, CancellationToken ct) =>
        store.ListAsync(status, Math.Max(0, page), Math.Clamp(size, 1, 100), ct);

    public async Task<SheetDetail> DetailAsync(Guid id, CancellationToken ct)
    {
        var sheet = await store.FindAsync(id, ct) ?? throw new DomainException(BillingError.NotFound);
        return await EnrichAsync(sheet, await store.LinesAsync(id, ct), ct);
    }

    private async Task<SheetDetail> EnrichAsync(SheetRow sheet, IReadOnlyList<LineRow> lines, CancellationToken ct)
    {
        var contract = await store.ContractAsync(sheet.ContractId, ct);
        return new(sheet, lines)
        {
            ContractNumber = contract?.Number,
            CustomerName = await store.CustomerNameAsync(sheet.CustomerId, ct),
            PendingCorrection = await store.PendingCorrectionAsync(sheet.Id, ct)
        };
    }

    public Task<IReadOnlyList<LineRow>> PreviewAsync(Guid contractId, Guid periodId, CancellationToken ct) =>
        tx.ExecuteAsync(async token => (IReadOnlyList<LineRow>)await PrepareAsync(contractId, periodId, null, token), ct);

    public Task<SheetDetail> CreateAsync(CreateSheetRequest request, Guid actor, CancellationToken ct) =>
        tx.ExecuteAsync(async token =>
        {
            if (request.ContractId == Guid.Empty || request.PeriodId == Guid.Empty ||
                request.PeriodFrom > request.PeriodTo || request.VolumeLockSeq < 0 ||
                request.Lines is null || request.Lines.Count == 0)
                throw new DomainException(BillingError.InvalidInput);

            var period = await volume.GetLockedPeriodAsync(request.PeriodId, token);
            if (period.ContractId != request.ContractId || period.PeriodFrom != request.PeriodFrom ||
                period.PeriodTo != request.PeriodTo || period.LockSeq != request.VolumeLockSeq)
                throw new DomainException(BillingError.InvalidInput, "Kỳ sản lượng đã thay đổi hoặc không thuộc hợp đồng.");

            var id = UuidV7.Next();
            var lines = await PrepareAsync(request.ContractId, request.PeriodId, id, token);
            var expected = lines.OrderBy(x => x.ServiceCode, StringComparer.Ordinal).ThenBy(x => x.SegmentFrom).ToArray();
            var supplied = request.Lines.OrderBy(x => x.ServiceCode, StringComparer.Ordinal).ThenBy(x => x.From).ToArray();
            if (supplied.Length != expected.Length || supplied.Where((line, i) =>
                line.ServiceCode != expected[i].ServiceCode || line.From != expected[i].SegmentFrom ||
                line.To != expected[i].SegmentTo || line.Quantity != expected[i].ActualQuantity ||
                line.PriceListId != expected[i].PriceListId).Any())
                throw new DomainException(BillingError.InvalidInput, "Sản lượng hoặc bảng giá đã thay đổi. Vui lòng tải lại dữ liệu.");

            var contract = await store.ContractAsync(request.ContractId, token)
                ?? throw new DomainException(BillingError.ContractInactive);
            var sheet = new SheetRow
            {
                Id = id, Number = await store.NextNumberAsync("ORIGINAL", period.PeriodFrom, token),
                Kind = "ORIGINAL", ContractId = request.ContractId, CustomerId = contract.CustomerId,
                PeriodId = request.PeriodId, PeriodFrom = period.PeriodFrom, PeriodTo = period.PeriodTo,
                VolumeLockSeq = period.LockSeq, Currency = contract.Currency, Status = "CALCULATED", CreatedBy = actor
            };
            (sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal) = BillingMath.Totals(lines);
            await store.InsertAsync(sheet, actor, token);
            foreach (var line in lines) await store.InsertLineAsync(line, token);
            await AuditAsync(sheet, "CREATED", null, null, token);
            return await EnrichAsync(sheet, lines, token);
        }, ct);

    private static void Editable(SheetRow sheet)
    {
        if (sheet.Status is not ("CALCULATED" or "RECONCILED" or "REVISION"))
            throw new DomainException(BillingError.InvalidState);
    }
    private static void Version(SheetRow sheet, long expected)
    {
        if (sheet.Version != expected) throw new DomainException(BillingError.Conflict);
    }
    public Task AuditAsync(SheetRow sheet, string action, string? from, string? note, CancellationToken ct, object? before = null, object? after = null) =>
        audit.AppendAsync(new(AuditKind.BUSINESS, users.Current().Id, users.Current().FullName,
            "PAYMENT_SHEET", sheet.Id, "PAYMENT_SHEET", sheet.Id, action, from, sheet.Status, note,
            Before: before, After: after), ct);

    public Task<SheetDetail> EditAsync(Guid id, Guid lineId, EditBillingLine request, CancellationToken ct) =>
        throw new DomainException(BillingError.InvalidInput,
            "Không cho chỉnh tiền trực tiếp. Hãy yêu cầu sửa dữ liệu nguồn và tính lại bảng.");

    public Task<SheetDetail> CorrectAsync(Guid id, BillingCorrection request, bool recalculate, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token); Editable(sheet); Version(sheet, request.ExpectedVersion);
        if (sheet.Kind != "ORIGINAL") throw new DomainException(BillingError.InvalidState, "Bảng điều chỉnh sử dụng các dòng tham chiếu bảng gốc.");
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 10)
            throw new DomainException(BillingError.InvalidInput, "Nội dung và căn cứ phải có ít nhất 10 ký tự.");
        var previous = await store.LinesAsync(id, token);
        var before = new { sheet.VolumeLockSeq, sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal, Lines = previous };
        IReadOnlyList<LineRow> next = previous;
        Guid? priceUsageId = null;
        var from = sheet.Status;
        if (recalculate)
        {
            var period = await volume.GetLockedPeriodAsync(sheet.PeriodId, token);
            // A new usage identity preserves the previous F05 capture as immutable evidence.
            priceUsageId = UuidV7.Next();
            next = await PrepareAsync(sheet.ContractId, sheet.PeriodId, priceUsageId, token);
            await store.ReplaceLinesAsync(id, next, token);
            sheet.VolumeLockSeq = period.LockSeq;
            (sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal) = BillingMath.Totals(next);
        }
        sheet.Status = "CALCULATED"; sheet.ReconciledBy = null;
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, recalculate ? "RECALCULATED" : "SOURCE_CORRECTION_REQUESTED", from, request.Reason.Trim(), token,
            before, new { sheet.VolumeLockSeq, sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal, PriceUsageId = priceUsageId, Lines = next });
        return await EnrichAsync(sheet, next, token);
    }, ct);
    private async Task ValidateAsync(SheetRow sheet, IReadOnlyList<LineRow> lines, CancellationToken ct)
    {
        if (await store.CorrectionPendingAsync(sheet.Id, ct))
            throw new DomainException(BillingError.InvalidState, "Đã ghi nhận yêu cầu sửa nguồn. Hãy sửa nguồn và tính lại trước khi đối soát.");
        if (lines.Count == 0 || lines.Any(l => l.Amount < 0 || l.TaxAmount < 0) ||
            BillingMath.Totals(lines) != (sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal))
            throw new DomainException(BillingError.InvalidInput, "Tổng tiền không khớp các dòng phí.");
        if (sheet.Kind == "ADJUSTMENT") { await ValidateCreditAsync(sheet, lines, ct); return; }
        var period = await volume.GetLockedPeriodAsync(sheet.PeriodId, ct);
        if (period.ContractId != sheet.ContractId || period.CustomerId != sheet.CustomerId || period.LockSeq != sheet.VolumeLockSeq ||
            period.PeriodFrom != sheet.PeriodFrom || period.PeriodTo != sheet.PeriodTo)
            throw new DomainException(BillingError.Conflict, "Kỳ sản lượng đã thay đổi từ lúc lập bảng.");
        var daily = await volume.AggregateDailyAsync(sheet.PeriodId, ct);
        var required = (await store.ContractServicesAsync(sheet.ContractId, ct))
            .Where(s => s.Mandatory && (s.ValidFrom is null || s.ValidFrom <= sheet.PeriodTo));
        if (required.Any(s => lines.All(l => l.ServiceCode != s.Code)))
            throw new DomainException(BillingError.InvalidInput, "Thiếu dòng dịch vụ bắt buộc.");
        foreach (var line in lines)
        {
            if (line.SegmentFrom < sheet.PeriodFrom || line.SegmentTo > sheet.PeriodTo ||
                daily.Where(d => d.ServiceCode == line.ServiceCode && d.Date >= line.SegmentFrom && d.Date <= line.SegmentTo)
                    .Sum(d => d.Quantity) != line.ActualQuantity)
                throw new DomainException(BillingError.Conflict, "Sản lượng thay đổi, không thể gửi duyệt.");
        }
        if (daily.Any(d => lines.Count(l => l.ServiceCode == d.ServiceCode && l.SegmentFrom <= d.Date && l.SegmentTo >= d.Date) != 1))
            throw new DomainException(BillingError.InvalidInput, "Có sản lượng bị bỏ sót hoặc tính trùng.");
    }
    private async Task ValidateCreditAsync(SheetRow sheet, IReadOnlyList<LineRow> lines, CancellationToken ct)
    {
        if (sheet.Kind != "ADJUSTMENT") return;
        var original = await store.FindAsync(sheet.AdjustsSheetId!.Value, ct)
            ?? throw new DomainException(BillingError.NotFound);
        if (original.Kind != "ORIGINAL" || original.Status is not ("APPROVED" or "SIGNING" or "SIGNED" or "ISSUED"))
            throw new DomainException(BillingError.InvalidState);
        foreach (var group in lines.GroupBy(l => l.AdjustsLineId))
        {
            var source = group.Key is { } sourceId ? await store.LineAsync(sourceId, ct) : null;
            if (source is null || source.SheetId != original.Id) throw new DomainException(BillingError.InvalidInput);
            if (sheet.AdjustmentEffect == "CREDIT" &&
                await store.ReservedCreditAsync(source.Id, sheet.Id, ct) + group.Sum(l => l.Amount + l.TaxAmount) > source.Amount + source.TaxAmount)
                throw new DomainException(BillingError.InvalidInput, "Tổng điều chỉnh giảm vượt giá trị dòng gốc còn lại.");
        }
    }
    public Task<SheetDetail> ReconcileAsync(Guid id, BillingVersion request, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token); Editable(sheet); Version(sheet, request.ExpectedVersion);
        var lines = await store.LinesAsync(id, token); await ValidateAsync(sheet, lines, token);
        var from = sheet.Status; sheet.Status = "RECONCILED"; sheet.ReconciledBy = users.Current().Id;
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, "RECONCILED", from, null, token);
        return await EnrichAsync(sheet, lines, token);
    }, ct);
    public Task<SheetDetail> SubmitAsync(Guid id, BillingVersion request, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token); Version(sheet, request.ExpectedVersion);
        if (sheet.Status != "RECONCILED") throw new DomainException(BillingError.InvalidState, "Phải xác nhận đối soát trước khi gửi duyệt.");
        var lines = await store.LinesAsync(id, token); await ValidateAsync(sheet, lines, token);
        var type = await documentTypes.GetAsync("PAYMENT_SHEET", token);
        if (!type.Active || !type.RequiresESign) throw new DomainException(BillingError.InvalidState, "Loại hồ sơ thanh toán phải hoạt động và yêu cầu ký điện tử.");
        if (sheet.Kind == "ORIGINAL") await holds.AcquireHoldAsync(sheet.PeriodId, id, sheet.VolumeLockSeq, token);
        var workflow = services.GetRequiredService<IWorkflowService>();
        var vars = new Dictionary<string, object?> { ["amount"] = sheet.GrandTotal, ["currency"] = sheet.Currency, ["customerId"] = sheet.CustomerId.ToString() };
        sheet.Status = "SUBMITTED"; await store.SaveAsync(sheet, users.Current().Id, token);
        var result = sheet.WorkflowInstanceId is null
            ? await workflow.StartAsync(new("PAYMENT_SHEET", id, users.Current().Id, vars), token)
            : await workflow.ResubmitAsync("PAYMENT_SHEET", id, users.Current().Id, vars, token);
        // The engine callbacks may already have advanced the document.
        sheet = await store.LockAsync(id, token); sheet.WorkflowInstanceId = result.InstanceId;
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, "SUBMITTED", "RECONCILED", null, token);
        return await EnrichAsync(sheet, lines, token);
    }, ct);
    public Task<SheetDetail> AdjustmentAsync(Guid originalId, CreateAdjustment request, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var source = await store.LockAsync(originalId, token);
        if (source.Kind != "ORIGINAL" || source.Status is not ("APPROVED" or "SIGNED" or "ISSUED")) throw new DomainException(BillingError.InvalidState);
        if (request.Effect is not ("CREDIT" or "DEBIT") || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length < 10)
            throw new DomainException(BillingError.InvalidInput, "Chọn CREDIT/DEBIT và nhập lý do ít nhất 10 ký tự.");
        var sheet = new SheetRow { Id = UuidV7.Next(), Number = await store.NextNumberAsync("ADJUSTMENT", source.PeriodFrom, token),
            Kind = "ADJUSTMENT", AdjustmentEffect = request.Effect, AdjustsSheetId = source.Id,
            ContractId = source.ContractId, CustomerId = source.CustomerId, PeriodId = source.PeriodId,
            PeriodFrom = source.PeriodFrom, PeriodTo = source.PeriodTo, VolumeLockSeq = source.VolumeLockSeq,
            Currency = source.Currency, Status = "CALCULATED", CreatedBy = users.Current().Id };
        await store.InsertAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, "ADJUSTMENT_CREATED", null, request.Reason.Trim(), token, after: new { originalId, request.Effect });
        return await EnrichAsync(sheet, [], token);
    }, ct);
    public Task<SheetDetail> AddAdjustmentLineAsync(Guid id, AddAdjustmentLine request, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token); Editable(sheet); Version(sheet, request.ExpectedVersion);
        if (sheet.Kind != "ADJUSTMENT" || request.Quantity <= 0 || decimal.Round(request.Quantity, 3) != request.Quantity)
            throw new DomainException(BillingError.InvalidInput);
        var source = await store.LineAsync(request.OriginalLineId, token);
        if (source is null || source.SheetId != sheet.AdjustsSheetId) throw new DomainException(BillingError.InvalidInput);
        var current = await store.LinesAsync(id, token);
        if (current.Any(l => l.AdjustsLineId == source.Id)) throw new DomainException(BillingError.InvalidInput, "Dòng gốc đã có trong bảng điều chỉnh.");
        var (auto, amount, tax) = BillingMath.Calculate(request.Quantity, source.UnitPriceSnapshot, 0, source.TaxRateSnapshot);
        var line = new LineRow { Id = UuidV7.Next(), SheetId = id, LineNo = current.Count + 1, ServiceCode = source.ServiceCode,
            ServiceNameSnapshot = source.ServiceNameSnapshot, UomSnapshot = source.UomSnapshot, SegmentFrom = source.SegmentFrom,
            SegmentTo = source.SegmentTo, ActualQuantity = request.Quantity, BilledQuantity = request.Quantity,
            UnitPriceSnapshot = source.UnitPriceSnapshot, TaxRateSnapshot = source.TaxRateSnapshot, PriceListId = source.PriceListId,
            PriceListVersion = source.PriceListVersion, AdjustsLineId = source.Id, AutoAmount = auto, Amount = amount, TaxAmount = tax };
        await store.InsertLineAsync(line, token);
        var all = await store.LinesAsync(id, token); await ValidateCreditAsync(sheet, all, token);
        var from = sheet.Status; sheet.Status = "CALCULATED"; sheet.ReconciledBy = null;
        (sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal) = BillingMath.Totals(all);
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, "ADJUSTMENT_LINE_ADDED", from, null, token, after: line);
        return await EnrichAsync(sheet, all, token);
    }, ct);
    public async Task<SheetDetail> SendSigningAsync(Guid id, CancellationToken ct)
    {
        await services.GetRequiredService<ISigningService>().RequestAsync("PAYMENT_SHEET", id, users.Current(), ct);
        return await DetailAsync(id, ct);
    }
    public Task<SheetDetail> IssueAsync(Guid id, BillingVersion request, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token); Version(sheet, request.ExpectedVersion);
        if (sheet.Status != "SIGNED") throw new DomainException(BillingError.InvalidState);
        var signing = await services.GetRequiredService<ISigningService>().LatestAsync("PAYMENT_SHEET", id, SystemUser.Instance, token);
        if (signing is null || signing.Status != "SIGNED" || signing.Id != sheet.SigningSessionId || signing.SignedFileId != sheet.SignedFileId || signing.SignedAt is null)
            throw new DomainException(BillingError.InvalidState, "Chưa có chứng từ ký điện tử hoàn tất.");
        sheet.Status = "ISSUED"; await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, "ISSUED", "SIGNED", null, token);
        await events.PublishAsync(new BillingIssued(metadata.Create(), sheet.Id, sheet.Number, sheet.CreatedBy), token);
        return await EnrichAsync(sheet, await store.LinesAsync(id, token), token);
    }, ct);

    public Task WorkflowAsync(Guid id, string target, ApprovalOutcome? outcome, string? note, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token);
        if (sheet.Status is not ("SUBMITTED" or "UNDER_REVIEW")) throw new DomainException(BillingError.InvalidState);
        if (target == "APPROVED")
        {
            if (outcome is null || !outcome.RequiresESign) throw new DomainException(BillingError.InvalidState, "Workflow thanh toán phải bật ký sau khi duyệt.");
            await ValidateAsync(sheet, await store.LinesAsync(id, token), token);
            sheet.WorkflowInstanceId = outcome.InstanceId;
        }
        var from = sheet.Status; sheet.Status = target;
        if (target is "REVISION" or "REJECTED")
        {
            sheet.ReconciledBy = null;
            if (sheet.Kind == "ORIGINAL") await holds.ReleaseHoldAsync(sheet.PeriodId, id, token);
        }
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, target, from, note, token);
    }, ct);

    public Task SigningCallbackAsync(Guid id, Guid sessionId, string target, Guid? fileId, string? hash, string? reason, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await store.LockAsync(id, token);
        if (target == "SIGNING")
        {
            if (sheet.Status != "APPROVED") throw new DomainException(BillingError.InvalidState);
            sheet.SigningSessionId = sessionId;
        }
        else
        {
            if (sheet.SigningSessionId != sessionId || sheet.Status != "SIGNING") return;
            var evidence = await services.GetRequiredService<ISigningService>().LatestAsync("PAYMENT_SHEET", id, SystemUser.Instance, token);
            if (evidence?.Id != sessionId) throw new DomainException(BillingError.InvalidState);
            if (target == "SIGNED" && (evidence.Status != "SIGNED" || evidence.SignedFileId != fileId || evidence.SignedFileSha256 != hash || evidence.SignedAt is null))
                throw new DomainException(BillingError.InvalidState);
            if (target == "APPROVED" && evidence.Status is not ("FAILED" or "CANCELLED" or "EXPIRED"))
                throw new DomainException(BillingError.InvalidState);
            sheet.SignedFileId = fileId;
        }
        var from = sheet.Status; sheet.Status = target;
        await store.SaveAsync(sheet, users.Current().Id, token);
        await AuditAsync(sheet, target == "APPROVED" ? "SIGNING_FAILED" : target, from, reason, token);
    }, ct);

    private async Task<List<LineRow>> PrepareAsync(Guid contractId, Guid periodId, Guid? sheetId, CancellationToken ct)
    {
        var period = await volume.GetLockedPeriodAsync(periodId, ct);
        var contract = await store.ContractAsync(contractId, ct);
        if (contract is null || contract.Status != "ACTIVE" || contract.EffectiveFrom > period.PeriodFrom ||
            contract.EffectiveTo < period.PeriodTo)
            throw new DomainException(BillingError.ContractInactive);
        if (period.ContractId != contractId || period.CustomerId != contract.CustomerId)
            throw new DomainException(BillingError.InvalidInput, "Kỳ không thuộc hợp đồng/khách hàng đã chọn.");
        var daily = await volume.AggregateDailyAsync(periodId, ct);
        var services = await store.ContractServicesAsync(contractId, ct);
        var selected = services.Where(s => s.ValidFrom is null || s.ValidFrom <= period.PeriodTo)
            .Where(s => s.Mandatory || daily.Any(d => d.ServiceCode == s.Code)).ToArray();
        if (selected.Length == 0 || daily.Any(d => !selected.Any(s => s.Code == d.ServiceCode &&
            (s.ValidFrom is null || s.ValidFrom <= d.Date))))
            throw new DomainException(BillingError.InvalidInput, "Sản lượng chứa dịch vụ ngoài hiệu lực hợp đồng hoặc không có dịch vụ tính phí.");
        var lines = new List<LineRow>();
        var captured = sheetId is { } documentId
            ? await snapshots.CaptureAsync(documentId, contractId, selected.Select(s => s.Code).ToArray(),
                LocalDate.FromDateOnly(period.PeriodFrom), LocalDate.FromDateOnly(period.PeriodTo), ct)
            : null;
        foreach (var service in selected.OrderBy(s => s.Code, StringComparer.Ordinal))
        {
            var start = service.ValidFrom is { } validFrom && validFrom > period.PeriodFrom ? validFrom : period.PeriodFrom;
            var from = LocalDate.FromDateOnly(start);
            var to = LocalDate.FromDateOnly(period.PeriodTo);
            IReadOnlyList<BillablePriceSnapshot> prices;
            if (captured is not null)
            {
                prices = captured.Where(p => p.Price.ServiceCode == service.Code && p.Price.To >= from).ToArray();
            }
            else
            {
                var resolution = await pricing.ResolveAsync(contractId, [service.Code], from, to, ct);
                if (resolution.Gaps.Count > 0) throw new DomainException(BillingError.PriceMissing, $"Thiếu giá cho {service.Code} trong kỳ.");
                var item = await catalog.ByCodeAsync(service.Code, ct)
                    ?? throw new DomainException(BillingError.InvalidInput);
                prices = resolution.Segments.Select(p => new BillablePriceSnapshot(p, item.Name, item.DefaultTaxRate)).ToArray();
            }
            foreach (var snapshot in prices.OrderBy(p => p.Price.From))
            {
                var price = snapshot.Price;
                var segmentFrom = price.From < from ? start : price.From.ToDateOnly();
                var segmentTo = price.To.ToDateOnly();
                if (price.Currency != contract.Currency)
                    throw new DomainException(BillingError.PriceMissing, "Tiền tệ bảng giá không khớp hợp đồng.");
                var records = daily.Where(d => d.ServiceCode == service.Code && d.Date >= segmentFrom && d.Date <= segmentTo).ToArray();
                if (records.Any(d => d.Uom != price.Uom))
                    throw new DomainException(BillingError.InvalidInput, "Đơn vị sản lượng không khớp bảng giá.");
                var actual = records.Sum(d => d.Quantity);
                var billed = Math.Max(actual, price.MinQty);
                var (auto, amount, tax) = BillingMath.Calculate(billed, price.UnitPrice, 0, snapshot.TaxRate);
                lines.Add(new LineRow
                {
                    Id = UuidV7.Next(), SheetId = sheetId ?? Guid.Empty, LineNo = lines.Count + 1,
                    ServiceCode = service.Code, ServiceNameSnapshot = snapshot.ServiceName, UomSnapshot = price.Uom,
                    SegmentFrom = segmentFrom, SegmentTo = segmentTo, ActualQuantity = actual, BilledQuantity = billed,
                    UnitPriceSnapshot = price.UnitPrice, PriceListId = price.PriceListId, PriceListVersion = price.PriceListVersion,
                    AutoAmount = auto, Amount = amount, TaxRateSnapshot = snapshot.TaxRate, TaxAmount = tax, Mandatory = service.Mandatory
                });
            }
        }
        if (lines.Count == 0) throw new DomainException(BillingError.PriceMissing);
        return lines;
    }
}
