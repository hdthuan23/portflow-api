using Dapper;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Web;

namespace PortFlow.Billing;

public sealed class BillingStore(DbSession session)
{
    private const string SheetColumns = """
        id AS "Id", number AS "Number", kind AS "Kind", adjustment_effect AS "AdjustmentEffect",
        adjusts_sheet_id AS "AdjustsSheetId", contract_id AS "ContractId", customer_id AS "CustomerId",
        period_id AS "PeriodId", period_from AS "PeriodFrom", period_to AS "PeriodTo",
        volume_lock_seq AS "VolumeLockSeq", currency AS "Currency", status AS "Status",
        subtotal AS "Subtotal", tax_total AS "TaxTotal", grand_total AS "GrandTotal",
        workflow_instance_id AS "WorkflowInstanceId", signing_session_id AS "SigningSessionId",
        signed_file_id AS "SignedFileId", version AS "Version"
        """;

    private const string LineColumns = """
        id AS "Id", sheet_id AS "SheetId", line_no AS "LineNo", service_code AS "ServiceCode",
        service_name_snapshot AS "ServiceNameSnapshot", uom_snapshot AS "UomSnapshot",
        segment_from AS "SegmentFrom", segment_to AS "SegmentTo",
        actual_quantity AS "ActualQuantity", billed_quantity AS "BilledQuantity",
        unit_price_snapshot AS "UnitPriceSnapshot", price_list_id AS "PriceListId",
        price_list_version AS "PriceListVersion", auto_amount AS "AutoAmount",
        manual_delta AS "ManualDelta", manual_reason AS "ManualReason", amount AS "Amount",
        tax_rate_snapshot AS "TaxRateSnapshot", tax_amount AS "TaxAmount",
        mandatory AS "Mandatory", adjusts_line_id AS "AdjustsLineId"
        """;

    private CommandDefinition Command(string sql, object? parameters = null, CancellationToken ct = default) =>
        new(sql, parameters, transaction: session.Transaction, cancellationToken: ct);

    public async Task<SheetRow?> FindAsync(Guid id, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<SheetRow>(
            Command($"SELECT {SheetColumns} FROM billing.payment_sheet WHERE id=@id", new { id }, ct));

    public async Task<IReadOnlyList<LineRow>> LinesAsync(Guid sheetId, CancellationToken ct) =>
        (await (await session.OpenAsync(ct)).QueryAsync<LineRow>(
            Command($"SELECT {LineColumns} FROM billing.payment_sheet_line WHERE sheet_id=@sheetId ORDER BY line_no",
                new { sheetId }, ct))).AsList();

    public async Task<LineRow?> LineAsync(Guid id, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<LineRow>(
            Command($"SELECT {LineColumns} FROM billing.payment_sheet_line WHERE id=@id", new { id }, ct));

    public async Task<PageResponse<SheetRow>> ListAsync(string? status, int page, int size, CancellationToken ct)
    {
        var connection = await session.OpenAsync(ct);
        var filter = "WHERE (@status IS NULL OR status=@status)";
        var args = new { status, limit = size, offset = page * size };
        var count = await connection.ExecuteScalarAsync<long>(Command(
            $"SELECT count(*) FROM billing.payment_sheet {filter}", args, ct));
        var rows = (await connection.QueryAsync<SheetRow>(Command(
            $"SELECT {SheetColumns} FROM billing.payment_sheet {filter} ORDER BY created_at DESC LIMIT @limit OFFSET @offset",
            args, ct))).AsList();
        return new PageResponse<SheetRow>(rows, count, page, size);
    }

    public async Task<string> NextNumberAsync(string kind, DateOnly periodFrom, CancellationToken ct)
    {
        var ym = periodFrom.ToString("yyyyMM");
        var seq = await (await session.OpenAsync(ct)).ExecuteScalarAsync<long>(Command("""
            INSERT INTO billing.sheet_number_counter(kind,year_month,last_seq) VALUES(@kind,@ym,1)
            ON CONFLICT(kind,year_month) DO UPDATE SET last_seq=billing.sheet_number_counter.last_seq+1
            RETURNING last_seq
            """, new { kind, ym }, ct));
        return $"{(kind == "ORIGINAL" ? "PS" : "PSA")}-{ym}-{seq:00000}";
    }

    public async Task InsertAsync(SheetRow sheet, Guid actor, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).ExecuteAsync(Command("""
            INSERT INTO billing.payment_sheet
            (id,number,kind,adjustment_effect,adjusts_sheet_id,contract_id,customer_id,period_id,
             period_from,period_to,volume_lock_seq,currency,status,subtotal,tax_total,grand_total,
             created_by,updated_by)
            VALUES (@Id,@Number,@Kind,@AdjustmentEffect,@AdjustsSheetId,@ContractId,@CustomerId,@PeriodId,
                    @PeriodFrom,@PeriodTo,@VolumeLockSeq,@Currency,@Status,@Subtotal,@TaxTotal,@GrandTotal,
                    @actor,@actor)
            """, new
        {
            sheet.Id, sheet.Number, sheet.Kind, sheet.AdjustmentEffect, sheet.AdjustsSheetId,
            sheet.ContractId, sheet.CustomerId, sheet.PeriodId, sheet.PeriodFrom, sheet.PeriodTo,
            sheet.VolumeLockSeq, sheet.Currency, sheet.Status, sheet.Subtotal, sheet.TaxTotal,
            sheet.GrandTotal, actor
        }, ct));

    public async Task InsertLineAsync(LineRow line, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).ExecuteAsync(Command("""
            INSERT INTO billing.payment_sheet_line
            (id,sheet_id,line_no,service_code,service_name_snapshot,uom_snapshot,segment_from,segment_to,
             actual_quantity,billed_quantity,unit_price_snapshot,price_list_id,price_list_version,
             auto_amount,manual_delta,manual_reason,amount,tax_rate_snapshot,tax_amount,mandatory,adjusts_line_id)
            VALUES (@Id,@SheetId,@LineNo,@ServiceCode,@ServiceNameSnapshot,@UomSnapshot,@SegmentFrom,@SegmentTo,
                    @ActualQuantity,@BilledQuantity,@UnitPriceSnapshot,@PriceListId,@PriceListVersion,
                    @AutoAmount,@ManualDelta,@ManualReason,@Amount,@TaxRateSnapshot,@TaxAmount,@Mandatory,@AdjustsLineId)
            """, line, ct));

    public async Task<VolumePeriodSource?> VolumePeriodAsync(Guid id, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<VolumePeriodSource>(Command("""
            SELECT contract_id AS "ContractId", period_from AS "PeriodFrom",
                   period_to AS "PeriodTo", status AS "Status", lock_seq AS "LockSeq"
            FROM volume.volume_period WHERE id=@id
            """, new { id }, ct));

    public async Task<IReadOnlyList<VolumeSource>> VolumesAsync(Guid periodId, CancellationToken ct) =>
        (await (await session.OpenAsync(ct)).QueryAsync<VolumeSource>(Command("""
            SELECT r.service_code AS "ServiceCode", p.period_from AS "SegmentFrom",
                   p.period_to AS "SegmentTo", sum(r.quantity) AS "Quantity"
            FROM volume.volume_record r
            JOIN volume.volume_period p ON p.id=r.period_id
            WHERE r.period_id=@periodId AND p.status='LOCKED' AND r.status='CONFIRMED'
            GROUP BY r.service_code,p.period_from,p.period_to
            ORDER BY r.service_code
            """, new { periodId }, ct))).AsList();

    public async Task<ContractSource?> ContractAsync(Guid id, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<ContractSource>(Command("""
            SELECT id AS "Id", customer_id AS "CustomerId", status AS "Status",
                   effective_from AS "EffectiveFrom", effective_to AS "EffectiveTo", currency AS "Currency"
            FROM contract.contract WHERE id=@id
            """, new { id }, ct));

    public async Task<PriceSource?> PriceAsync(Guid priceListId, string serviceCode, DateOnly from, DateOnly to,
        Guid contractId, Guid customerId, string currency, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<PriceSource>(Command("""
            SELECT p.id AS "PriceListId", p.list_version AS "Version", l.unit_price AS "UnitPrice",
                   l.uom AS "Uom", s.name AS "ServiceName", s.default_tax_rate AS "TaxRate",
                   cs.mandatory AS "Mandatory"
            FROM pricing.price_list p
            JOIN pricing.price_list_line l ON l.price_list_id=p.id
            JOIN pricing.service s ON s.code=l.service_code
            JOIN pricing.service_group sg ON sg.id=s.group_id
            JOIN contract.contract_service cs ON cs.contract_id=@contractId AND cs.service_code=l.service_code
            WHERE p.id=@priceListId AND l.service_code=@serviceCode
              AND p.status IN ('EFFECTIVE','SUPERSEDED','EXPIRED')
              AND p.currency=@currency AND p.valid_from<=@from AND (p.valid_to IS NULL OR p.valid_to>=@to)
              AND (p.scope='GLOBAL' OR (p.scope='CONTRACT' AND p.scope_id=@contractId)
                   OR (p.scope='CUSTOMER' AND p.scope_id=@customerId)
                   OR (p.scope='SERVICE_GROUP' AND p.scope_id=sg.id))
              AND (cs.valid_from IS NULL OR cs.valid_from<=@from)
            """, new { priceListId, serviceCode, from, to, contractId, customerId, currency }, ct));

    public async Task MarkPriceUsedAsync(Guid priceListId, DateOnly billedThrough, CancellationToken ct) =>
        await (await session.OpenAsync(ct)).ExecuteAsync(Command("""
            UPDATE pricing.price_list SET used_in_billing=true,
                billed_through=GREATEST(coalesce(billed_through,@billedThrough),@billedThrough)
            WHERE id=@priceListId
            """, new { priceListId, billedThrough }, ct));

}

public sealed class ContractSource
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string Status { get; set; } = "";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly EffectiveTo { get; set; }
    public string Currency { get; set; } = "";
}

public sealed class PriceSource
{
    public Guid PriceListId { get; set; }
    public int Version { get; set; }
    public decimal UnitPrice { get; set; }
    public string Uom { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public decimal TaxRate { get; set; }
    public bool Mandatory { get; set; }
}

public sealed class VolumePeriodSource
{
    public Guid ContractId { get; set; }
    public DateOnly PeriodFrom { get; set; }
    public DateOnly PeriodTo { get; set; }
    public string Status { get; set; } = "";
    public int LockSeq { get; set; }
}

public sealed class VolumeSource
{
    public string ServiceCode { get; set; } = "";
    public DateOnly SegmentFrom { get; set; }
    public DateOnly SegmentTo { get; set; }
    public decimal Quantity { get; set; }
}
