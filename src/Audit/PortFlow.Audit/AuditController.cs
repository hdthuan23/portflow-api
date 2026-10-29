using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortFlow.Identity.Api;
using PortFlow.Shared.Security;

namespace PortFlow.Audit;
[ApiController, Route("api/v1/audit")]
public sealed class AuditController(AuditQueryService query) : ControllerBase
{
    [HttpGet("timeline"), RequirePermission(Permission.AUDIT_READ)]
    public Task<IReadOnlyList<AuditEntry>> Timeline(string rootType, Guid rootId, CancellationToken ct) => query.TimelineAsync(rootType, rootId, ct);
    [HttpGet, RequirePermission(Permission.AUDIT_READ_ALL)]
    public Task<IReadOnlyList<AuditEntry>> Search(string? entityType, Guid? entityId, string? action, CancellationToken ct) => query.SearchAsync(entityType, entityId, action, ct);
    [HttpGet("{id:long}"), RequirePermission(Permission.AUDIT_READ)]
    public async Task<ActionResult<AuditEntry>> Get(long id, CancellationToken ct) => await query.GetAsync(id, ct) is { } e ? Ok(e) : NotFound();
    [HttpPost("verify-chain"), RequirePermission(Permission.SYSTEM_ADMIN)]
    public Task<VerifyResult> Verify(VerifyRequest request, CancellationToken ct) => query.VerifyAsync(request.From, request.To, ct);
}
public sealed record VerifyRequest(DateTimeOffset? From, DateTimeOffset? To);
public sealed record VerifyResult(bool Valid, int CheckedCount, long? FirstBrokenId, string? ExpectedHash, string? ActualHash);
public sealed class AuditQueryService(AuditDbContext db)
{
    public Task<IReadOnlyList<AuditEntry>> TimelineAsync(string root, Guid id, CancellationToken ct) => db.Entries.AsNoTracking().Where(x=>x.RootType==root&&x.RootId==id).OrderBy(x=>x.Id).ToListAsync(ct).ContinueWith(t=>(IReadOnlyList<AuditEntry>)t.Result,ct);
    public async Task<IReadOnlyList<AuditEntry>> SearchAsync(string? type, Guid? id, string? action, CancellationToken ct) => await db.Entries.AsNoTracking().Where(x=>(type==null||x.EntityType==type)&&(id==null||x.EntityId==id)&&(action==null||x.Action==action)).OrderByDescending(x=>x.Id).Take(500).ToListAsync(ct);
    public Task<AuditEntry?> GetAsync(long id, CancellationToken ct) => db.Entries.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
    public async Task<VerifyResult> VerifyAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var rows=await db.Entries.AsNoTracking().Where(x=>(from==null||x.OccurredAt>=from)&&(to==null||x.OccurredAt<=to)).OrderBy(x=>x.Id).ToListAsync(ct); var previous=rows.Count==0?new string('0',64):rows[0].PrevHash;
        foreach(var e in rows){var expected=HashChain.Compute(new AuditEntry{Id=e.Id,OccurredAt=e.OccurredAt,Kind=e.Kind,ActorId=e.ActorId,ActorNameSnapshot=e.ActorNameSnapshot,OnBehalfOf=e.OnBehalfOf,EntityType=e.EntityType,EntityId=e.EntityId,RootType=e.RootType,RootId=e.RootId,Action=e.Action,FromStatus=e.FromStatus,ToStatus=e.ToStatus,Note=e.Note,CorrelationId=e.CorrelationId,Before=e.Before,After=e.After,Payload=e.Payload,PrevHash=e.PrevHash}); if(e.PrevHash!=previous||e.Hash!=expected)return new(false,rows.IndexOf(e)+1,e.Id,expected,e.Hash);previous=e.Hash;} return new(true,rows.Count,null,null,null);
    }
}
