using PortFlow.Shared.Audit;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PortFlow.Identity.Api;
using PortFlow.Contract.Api;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Security;

namespace PortFlow.Audit;

[ApiController, Route("api/v1/audit")]
public sealed class AuditController(AuditQueryService query) : ControllerBase
{
    [HttpGet("timeline"), Authorize]
    public Task<AuditPage> Timeline(string rootType, Guid rootId, string? kinds = null, int page = 1, int size = 200, CancellationToken ct = default) =>
        query.TimelineAsync(rootType, rootId, kinds, page, size, ct);

    [HttpGet, RequirePermission(Permission.AUDIT_READ_ALL)]
    public Task<AuditPage> Search(string? entityType, Guid? entityId, Guid? actorId, string? action,
        DateTimeOffset? from, DateTimeOffset? to, string? correlationId, int page = 1, int size = 50,
        CancellationToken ct = default) =>
        query.SearchAsync(new(entityType, entityId, actorId, action, from, to, correlationId, page, size), ct);

    [HttpGet("{id:long}"), Authorize]
    public async Task<ActionResult<AuditEntry>> Get(long id, CancellationToken ct) => await query.GetAsync(id, ct) is { } e ? Ok(e) : NotFound();

    [HttpPost("verify-chain"), RequirePermission(Permission.SYSTEM_ADMIN)]
    public Task<VerifyResult> Verify(VerifyRequest request, CancellationToken ct) => query.VerifyAsync(request.From, request.To, ct);

    [HttpGet("export"), RequirePermission(Permission.AUDIT_EXPORT)]
    public async Task Export([FromQuery] AuditExportQuery export, CancellationToken ct)
    {
        Response.ContentType = "text/csv; charset=utf-8";
        Response.Headers["Content-Disposition"] = "attachment; filename=\"audit-export.csv\"";
        await query.ExportCsvAsync(Response.Body, export, HttpContext.RequestAborted);
    }
}

public sealed record VerifyRequest(DateTimeOffset? From, DateTimeOffset? To);
public sealed record VerifyResult(bool Valid, int CheckedCount, long? FirstBrokenId, string? ExpectedHash, string? ActualHash);
public sealed record AuditPage(IReadOnlyList<AuditEntry> Items, int Page, int Size, int Total);
public sealed record AuditSearchQuery(string? EntityType, Guid? EntityId, Guid? ActorId, string? Action,
    DateTimeOffset? From, DateTimeOffset? To, string? CorrelationId, int Page = 1, int Size = 50);
public sealed record AuditExportQuery(string? RootType, Guid? RootId, Guid? ActorId, string? Action,
    DateTimeOffset? From, DateTimeOffset? To, string? CorrelationId);

public sealed class AuditQueryService(AuditDbContext db, IAuditAppender appender, ICurrentUserProvider users,
    IScopePermissionEvaluator scopes, IContractQuery contracts)
{
    public async Task<AuditPage> TimelineAsync(string root, Guid id, string? kinds, int page, int size, CancellationToken ct)
    {
        await RequireRootAccessAsync(root, id, ct);
        var allowedKinds = string.IsNullOrWhiteSpace(kinds)
            ? Array.Empty<AuditKind>()
            : kinds.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Enum.TryParse<AuditKind>(x, true, out var kind)
                    ? kind
                    : throw AuditErrors.Exception(AuditErrors.InvalidRange, $"Unknown audit kind: {x}"))
                .Distinct().ToArray();
        var query = db.Entries.AsNoTracking().Where(x => x.RootType == root && x.RootId == id);
        if (root == "ADDENDUM" && await contracts.GetAddendumParentAsync(id, ct) is { } parent)
        {
            query = db.Entries.AsNoTracking().Where(x =>
                (x.RootType == "ADDENDUM" && x.RootId == id) ||
                (x.RootType == "CONTRACT" && x.RootId == parent && x.EntityType == "ADDENDUM" && x.EntityId == id));
        }
        if (allowedKinds.Length > 0) query = query.Where(x => allowedKinds.Contains(x.Kind));
        return await PageAsync(query.OrderByDescending(x => x.Id), page, size, ct);
    }

    public async Task<AuditPage> SearchAsync(AuditSearchQuery filter, CancellationToken ct)
    {
        ValidateRange(filter.From, filter.To);
        var query = Filter(db.Entries.AsNoTracking(), filter.EntityType, filter.EntityId, filter.ActorId,
            filter.Action, filter.From, filter.To, filter.CorrelationId);
        return await PageAsync(query.OrderByDescending(x => x.Id), filter.Page, filter.Size, ct);
    }

    public async Task<AuditEntry?> GetAsync(long id, CancellationToken ct)
    {
        RequireAuditRead();
        var entry = await db.Entries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (entry is not null)
            await RequireRootAccessAsync(entry.RootType, entry.RootId, ct);
        return entry;
    }

    private ICurrentUser RequireAuditRead()
    {
        var user = users.Current();
        if (!user.Permissions.Contains(Permission.AUDIT_READ) &&
            !user.Permissions.Contains(Permission.AUDIT_READ_ALL))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN);
        return user;
    }

    private async Task RequireRootAccessAsync(string root, Guid id, CancellationToken ct)
    {
        var user = RequireAuditRead();
        // ReadAll already authorizes searching the full audit log.
        if (user.Permissions.Contains(Permission.AUDIT_READ_ALL) || root is not ("CONTRACT" or "ADDENDUM"))
            return;
        if (!user.Permissions.Contains(Permission.CONTRACT_READ))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN);
        if (!await scopes.HasPermissionAsync(user, id, root, ct))
            throw new DomainException(SysErrorCode.SYS_NOT_FOUND);
    }

    public async Task<VerifyResult> VerifyAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        if (from is null || to is null) throw AuditErrors.Exception(AuditErrors.InvalidRange, "Both from and to are required");
        ValidateRange(from, to);
        var query = db.Entries.AsNoTracking().AsQueryable();
        if (from is not null) query = query.Where(x => x.OccurredAt >= from);
        if (to is not null) query = query.Where(x => x.OccurredAt <= to);
        var rows = await query.OrderBy(x => x.Id).ToListAsync(ct);
        var previous = rows.Count == 0
            ? new string('0', 64)
            : await db.Entries.AsNoTracking().Where(x => x.Id < rows[0].Id)
                .OrderByDescending(x => x.Id).Select(x => x.Hash).FirstOrDefaultAsync(ct) ?? new string('0', 64);
        for (var index = 0; index < rows.Count; index++)
        {
            var entry = rows[index];
            var expected = HashChain.Compute(entry);
            if (!string.Equals(entry.PrevHash, previous, StringComparison.Ordinal)
                || !string.Equals(entry.Hash, expected, StringComparison.Ordinal))
                return new(false, index + 1, entry.Id, expected, entry.Hash);
            previous = entry.Hash;
        }
        return new(true, rows.Count, null, null, null);
    }

    public async Task ExportCsvAsync(Stream output, AuditExportQuery filter, CancellationToken ct)
    {
        if ((filter.RootId is not null) != (filter.RootType is not null))
            throw AuditErrors.Exception(AuditErrors.InvalidRange, "rootType and rootId must be supplied together");
        if (filter.RootId is null && (filter.From is null || filter.To is null))
            throw AuditErrors.Exception(AuditErrors.ExportScopeRequired);
        ValidateRange(filter.From, filter.To);
        if (filter.RootId is { } rootId && filter.RootType is "CONTRACT" or "ADDENDUM")
            await RequireRootAccessAsync(filter.RootType, rootId, ct);

        var actor = users.Current();
        await appender.AppendAsync(new(AuditKind.BUSINESS, actor.Id, actor.FullName, "AuditExport", Guid.NewGuid(),
            filter.RootType ?? "AUDIT_QUERY", filter.RootId ?? Guid.NewGuid(), "EXPORTED",
            Payload: new { filter.RootType, filter.RootId, filter.ActorId, filter.Action, filter.From, filter.To, filter.CorrelationId }), ct);

        await using var writer = new StreamWriter(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), 16 * 1024, leaveOpen: true);
        await writer.WriteLineAsync("occurred_at,actor,on_behalf_of,entity_type,entity_id,action,from_status,to_status,note,correlation_id,hash");
        var query = Filter(db.Entries.AsNoTracking(), null, null, filter.ActorId, filter.Action,
            filter.From, filter.To, filter.CorrelationId);
        if (filter.RootId is not null) query = query.Where(x => x.RootType == filter.RootType && x.RootId == filter.RootId);
        await foreach (var entry in query.OrderBy(x => x.Id).AsAsyncEnumerable().WithCancellation(ct))
        {
            var line = string.Join(',', Csv(entry.OccurredAt.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffffzzz")),
                Csv(entry.ActorNameSnapshot), Csv(entry.OnBehalfOf?.ToString()), Csv(entry.EntityType), Csv(entry.EntityId.ToString()),
                Csv(entry.Action), Csv(entry.FromStatus), Csv(entry.ToStatus), Csv(entry.Note), Csv(entry.CorrelationId), Csv(entry.Hash));
            await writer.WriteLineAsync(line.AsMemory(), ct);
        }
        await writer.FlushAsync(ct);
    }

    private static IQueryable<AuditEntry> Filter(IQueryable<AuditEntry> query, string? entityType, Guid? entityId,
        Guid? actorId, string? action, DateTimeOffset? from, DateTimeOffset? to, string? correlationId)
    {
        if (!string.IsNullOrWhiteSpace(entityType)) query = query.Where(x => x.EntityType == entityType);
        if (entityId is not null) query = query.Where(x => x.EntityId == entityId);
        if (actorId is not null) query = query.Where(x => x.ActorId == actorId);
        if (!string.IsNullOrWhiteSpace(action)) query = query.Where(x => x.Action == action);
        if (from is not null) query = query.Where(x => x.OccurredAt >= from);
        if (to is not null) query = query.Where(x => x.OccurredAt <= to);
        if (!string.IsNullOrWhiteSpace(correlationId)) query = query.Where(x => x.CorrelationId == correlationId);
        return query;
    }

    private static async Task<AuditPage> PageAsync(IOrderedQueryable<AuditEntry> query, int page, int size, CancellationToken ct)
    {
        page = Math.Max(1, page);
        size = Math.Clamp(size, 1, 200);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new(items, page, size, total);
    }

    private static void ValidateRange(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from is not null && to is not null && to < from)
            throw AuditErrors.Exception(AuditErrors.InvalidRange);
        if (from is not null && to is not null && to.Value - from.Value > TimeSpan.FromDays(31))
            throw AuditErrors.Exception(AuditErrors.RangeTooLarge);
    }

    private static string Csv(string? value)
    {
        value ??= "";
        if (value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r') value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
