using Dapper;
using Microsoft.AspNetCore.Mvc;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Security;

namespace PortFlow.Billing;

public sealed class BillingContractOption
{
    public Guid Id { get; set; }
    public string Number { get; set; } = "";
    public string Title { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public string EffectiveFrom { get; set; } = "";
    public string EffectiveTo { get; set; } = "";
    public string Currency { get; set; } = "";
}
public sealed class BillingPeriodOption
{
    public Guid Id { get; set; }
    public Guid ContractId { get; set; }
    public string PeriodFrom { get; set; } = "";
    public string PeriodTo { get; set; } = "";
    public int LockSeq { get; set; }
    public string Status { get; set; } = "";
}
public sealed class BillingServiceOption
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Uom { get; set; } = "";
    public bool Mandatory { get; set; }
    public Guid PriceListId { get; set; }
    public string PriceListCode { get; set; } = "";
    public decimal UnitPrice { get; set; }
}
public sealed class BillingVolumeOption
{
    public string ServiceCode { get; set; } = "";
    public string SegmentFrom { get; set; } = "";
    public string SegmentTo { get; set; } = "";
    public decimal Quantity { get; set; }
}
public sealed record BillingCreateOptions(IReadOnlyList<BillingContractOption> Contracts,
    IReadOnlyList<BillingPeriodOption> Periods, IReadOnlyList<BillingServiceOption> Services,
    IReadOnlyList<BillingVolumeOption> Volumes);

[ApiController]
[Route("api/v1/payment-sheets/create-options")]
public sealed class BillingCreateOptionsController(DbSession session) : ControllerBase
{
    [HttpGet]
    [RequirePermission("PaymentSheet.Create")]
    public async Task<BillingCreateOptions> Get([FromQuery] Guid? contractId,
        [FromQuery] Guid? periodId, CancellationToken ct)
    {
        var connection = await session.OpenAsync(ct);
        var contracts = (await connection.QueryAsync<BillingContractOption>(new CommandDefinition("""
            SELECT c.id AS "Id", c.number AS "Number", c.title AS "Title",
                   customer.name AS "CustomerName", c.effective_from::text AS "EffectiveFrom",
                   c.effective_to::text AS "EffectiveTo", c.currency AS "Currency"
            FROM contract.contract c JOIN customer.customer customer ON customer.id=c.customer_id
            WHERE c.status='ACTIVE' ORDER BY c.number
            """, cancellationToken: ct))).AsList();
        var periods = (await connection.QueryAsync<BillingPeriodOption>(new CommandDefinition("""
            SELECT p.id AS "Id", p.contract_id AS "ContractId",
                   p.period_from::text AS "PeriodFrom", p.period_to::text AS "PeriodTo",
                   p.lock_seq AS "LockSeq", p.status AS "Status"
            FROM volume.volume_period p
            WHERE p.status='LOCKED' AND (@contractId IS NULL OR p.contract_id=@contractId)
            ORDER BY p.period_from DESC
            """, new { contractId }, cancellationToken: ct))).AsList();
        var services = (await connection.QueryAsync<BillingServiceOption>(new CommandDefinition("""
            SELECT s.code AS "Code", s.name AS "Name", l.uom AS "Uom",
                   cs.mandatory AS "Mandatory", p.id AS "PriceListId",
                   p.code AS "PriceListCode", l.unit_price AS "UnitPrice"
            FROM contract.contract_service cs
            JOIN contract.contract c ON c.id=cs.contract_id
            JOIN pricing.service s ON s.code=cs.service_code
            JOIN pricing.price_list_line l ON l.service_code=s.code
            JOIN pricing.price_list p ON p.id=l.price_list_id
            WHERE cs.contract_id=@contractId AND c.status='ACTIVE'
              AND p.status IN ('EFFECTIVE','SUPERSEDED','EXPIRED')
              AND p.currency=c.currency
              AND (p.scope='GLOBAL' OR (p.scope='CONTRACT' AND p.scope_id=c.id)
                   OR (p.scope='CUSTOMER' AND p.scope_id=c.customer_id)
                   OR (p.scope='SERVICE_GROUP' AND p.scope_id=s.group_id))
              AND (@periodId IS NULL OR EXISTS (
                  SELECT 1 FROM volume.volume_period dp WHERE dp.id=@periodId AND dp.status='LOCKED'
                    AND p.valid_from<=dp.period_from
                    AND (p.valid_to IS NULL OR p.valid_to>=dp.period_to)
                    AND (cs.valid_from IS NULL OR cs.valid_from<=dp.period_from)))
            ORDER BY s.code,
                CASE p.scope WHEN 'CONTRACT' THEN 0 WHEN 'CUSTOMER' THEN 1
                             WHEN 'SERVICE_GROUP' THEN 2 ELSE 3 END,
                p.valid_from DESC, p.list_version DESC
            """, new { contractId, periodId }, cancellationToken: ct))).AsList();
        var volumes = (await connection.QueryAsync<BillingVolumeOption>(new CommandDefinition("""
            SELECT r.service_code AS "ServiceCode", p.period_from::text AS "SegmentFrom",
                   p.period_to::text AS "SegmentTo", sum(r.quantity) AS "Quantity"
            FROM volume.volume_record r
            JOIN volume.volume_period p ON p.id=r.period_id
            WHERE r.period_id=@periodId AND p.status='LOCKED' AND r.status='CONFIRMED'
            GROUP BY r.service_code,p.period_from,p.period_to
            ORDER BY r.service_code
            """, new { periodId }, cancellationToken: ct))).AsList();
        return new BillingCreateOptions(contracts, periods, services, volumes);
    }
}
