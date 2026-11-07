using PortFlow.Shared.Domain;
using PortFlow.Shared.Id;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Web;

namespace PortFlow.Billing;

public sealed class BillingService(BillingStore store, ITransactionRunner tx)
{
    public Task<PageResponse<SheetRow>> ListAsync(string? status, int page, int size, CancellationToken ct) =>
        store.ListAsync(status, Math.Max(0, page), Math.Clamp(size, 1, 100), ct);

    public async Task<SheetDetail> DetailAsync(Guid id, CancellationToken ct)
    {
        var sheet = await RequireAsync(id, ct);
        return new SheetDetail(sheet, await store.LinesAsync(id, ct));
    }

    public Task<SheetDetail> CreateAsync(CreateSheetRequest request, Guid actor, CancellationToken ct) =>
        tx.ExecuteAsync(async token =>
        {
            if (request.ContractId == Guid.Empty || request.PeriodId == Guid.Empty ||
                request.PeriodFrom > request.PeriodTo || request.VolumeLockSeq < 0 ||
                request.Lines is null || request.Lines.Count == 0)
                throw new DomainException(BillingError.InvalidInput);

            var period = await store.DemoPeriodAsync(request.PeriodId, token);
            if (period is null || period.ContractId != request.ContractId || period.Status != "LOCKED" ||
                period.PeriodFrom != request.PeriodFrom || period.PeriodTo != request.PeriodTo ||
                period.LockSeq != request.VolumeLockSeq)
                throw new DomainException(BillingError.InvalidInput, "Kỳ sản lượng chưa khóa hoặc không thuộc hợp đồng");

            var volumes = await store.DemoVolumesAsync(request.PeriodId, token);
            if (volumes.Count == 0 || request.Lines.Count != volumes.Count ||
                !request.Lines.OrderBy(line => line.ServiceCode).ThenBy(line => line.From).ThenBy(line => line.To)
                    .Zip(volumes, (line, volume) =>
                        line.ServiceCode == volume.ServiceCode && line.From == volume.SegmentFrom &&
                        line.To == volume.SegmentTo && line.Quantity == volume.Quantity).All(match => match))
                throw new DomainException(BillingError.InvalidInput,
                    "Dòng dịch vụ hoặc sản lượng không khớp dữ liệu kỳ đã khóa");

            var contract = await store.ContractAsync(request.ContractId, token);
            if (contract is null || contract.Status != "ACTIVE" ||
                contract.EffectiveFrom > request.PeriodFrom || contract.EffectiveTo < request.PeriodTo)
                throw new DomainException(BillingError.ContractInactive);

            var id = UuidV7.Next();
            var sheet = new SheetRow
            {
                Id = id,
                Number = await store.NextNumberAsync("ORIGINAL", request.PeriodFrom, token),
                Kind = "ORIGINAL", ContractId = request.ContractId, CustomerId = contract.CustomerId,
                PeriodId = request.PeriodId, PeriodFrom = request.PeriodFrom, PeriodTo = request.PeriodTo,
                VolumeLockSeq = request.VolumeLockSeq, Currency = contract.Currency, Status = "CALCULATED"
            };
            var lines = new List<LineRow>();
            foreach (var (input, index) in request.Lines.Select((item, i) => (item, i)))
            {
                if (string.IsNullOrWhiteSpace(input.ServiceCode) || input.From < request.PeriodFrom ||
                    input.To > request.PeriodTo || input.From > input.To || input.Quantity < 0 ||
                    decimal.Round(input.Quantity, 3) != input.Quantity)
                    throw new DomainException(BillingError.InvalidInput);
                var price = await store.PriceAsync(input.PriceListId, input.ServiceCode, input.From, input.To,
                    request.ContractId, contract.CustomerId, contract.Currency, token)
                    ?? throw new DomainException(BillingError.PriceMissing,
                        $"Thiếu giá hiệu lực cho {input.ServiceCode} ({input.From}–{input.To})");
                var (auto, amount, tax) = BillingMath.Calculate(input.Quantity, price.UnitPrice, 0, price.TaxRate);
                lines.Add(new LineRow
                {
                    Id = UuidV7.Next(), SheetId = id, LineNo = index + 1,
                    ServiceCode = input.ServiceCode, ServiceNameSnapshot = price.ServiceName,
                    UomSnapshot = price.Uom, SegmentFrom = input.From, SegmentTo = input.To,
                    ActualQuantity = input.Quantity, BilledQuantity = input.Quantity,
                    UnitPriceSnapshot = price.UnitPrice, PriceListId = price.PriceListId,
                    PriceListVersion = price.Version, AutoAmount = auto, Amount = amount,
                    TaxRateSnapshot = price.TaxRate, TaxAmount = tax, Mandatory = price.Mandatory
                });
                await store.MarkPriceUsedAsync(price.PriceListId, input.To, token);
            }
            EnsureNoOverlappingLines(lines);
            (sheet.Subtotal, sheet.TaxTotal, sheet.GrandTotal) = BillingMath.Totals(lines);
            await store.InsertAsync(sheet, actor, token);
            foreach (var line in lines) await store.InsertLineAsync(line, token);
            return new SheetDetail(sheet, lines);
        }, ct);

    private async Task<SheetRow> RequireAsync(Guid id, CancellationToken ct) =>
        await store.FindAsync(id, ct) ?? throw new DomainException(BillingError.NotFound);

    private static void EnsureNoOverlappingLines(IReadOnlyList<LineRow> lines)
    {
        foreach (var group in lines.GroupBy(line => line.ServiceCode))
        {
            var ordered = group.OrderBy(line => line.SegmentFrom).ToList();
            for (var i = 1; i < ordered.Count; i++)
                if (ordered[i].SegmentFrom <= ordered[i - 1].SegmentTo)
                    throw new DomainException(BillingError.InvalidInput,
                        $"Các khoảng ngày của {group.Key} bị chồng lên nhau");
        }
    }
}
