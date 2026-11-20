using Dapper;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using PortFlow.Shared.Persistence;

namespace PortFlow.Pricing;

// Read-only catalog needed by the existing forms. Catalog writes/pricing workflows remain F05 work.
[ApiController, Route("api/v1"), Authorize]
public sealed class CatalogController(DbSession session) : ControllerBase
{
    [HttpGet("services")]
    public async Task<object> Services([FromQuery] bool? active, [FromQuery] string? groupCode, [FromQuery] string? q)
    {
        var conn = await session.OpenAsync(HttpContext.RequestAborted);
        return await conn.QueryAsync(new CommandDefinition("""
            SELECT s.id,s.code,s.name,g.code AS "groupCode",s.group_id AS "groupId",s.uom,
                s.mandatory_default AS "mandatoryDefault",s.default_tax_rate AS "defaultTaxRate",s.active,s.version
            FROM pricing.service s JOIN pricing.service_group g ON g.id=s.group_id
            WHERE (@active::boolean IS NULL OR s.active=@active) AND (@groupCode::text IS NULL OR g.code=@groupCode)
                AND (@q::text IS NULL OR s.code ILIKE @q OR s.name ILIKE @q) ORDER BY g.code,s.code
            """, new { active, groupCode, q = string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%" }, session.Transaction, cancellationToken: HttpContext.RequestAborted));
    }
    [HttpGet("service-groups")]
    public async Task<object> Groups() => await (await session.OpenAsync(HttpContext.RequestAborted)).QueryAsync(new CommandDefinition("SELECT id,code,name,active,version FROM pricing.service_group ORDER BY code", transaction: session.Transaction, cancellationToken: HttpContext.RequestAborted));
}