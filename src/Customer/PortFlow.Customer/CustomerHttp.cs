using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

using Dapper;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using NodaTime;

using PortFlow.Customer.Api;
using PortFlow.Customer.Api.Events;
using PortFlow.Identity.Api;
using PortFlow.Shared.Config;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Events;
using PortFlow.Shared.Id;
using PortFlow.Shared.Idempotency;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Security;
using PortFlow.Shared.Time;

namespace PortFlow.Customer;

public static class CustomerHttpRegistration
{
    public static IServiceCollection AddCustomerHttp(this IServiceCollection services)
    {
        services.AddScoped<CustomerRecords>();
        services.AddControllers().AddApplicationPart(typeof(CustomerController).Assembly);
        return services;
    }
}

public sealed record Representative(string? FullName, string? Position);
public sealed record Contact(string? Name, string? Email, string? Phone, string? Role, bool Primary);
public sealed record CustomerInput(string? Name, string? TaxCode, string? Address, Representative? Representative, IReadOnlyList<Contact>? Contacts);
public sealed class CustomerRow
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string TaxCode { get; set; } = "";
    public string? Address { get; set; }
    public string RepresentativeJson { get; set; } = "{}";
    public string ContactsJson { get; set; } = "[]";
    public string Status { get; set; } = "";
    public string? StatusReason { get; set; }
    public Guid OwnerDepartmentId { get; set; }
    public Instant CreatedAt { get; set; }
    public Instant UpdatedAt { get; set; }
    public long Version { get; set; }
    public object View(ICurrentUser user) => new
    {
        Id,
        Code,
        Name,
        TaxCode,
        Address,
        Representative = JsonSerializer.Deserialize<Representative>(RepresentativeJson, JsonConfig.Options),
        Contacts = JsonSerializer.Deserialize<Contact[]>(ContactsJson, JsonConfig.Options),
        Status,
        StatusReason,
        OwnerDepartmentId,
        CreatedAt,
        UpdatedAt,
        Version,
        AllowedActions = new[] { user.Permissions.Contains("Customer.Update") ? "UPDATE" : null,
            user.Permissions.Contains("Customer.Suspend") ? Status == "ACTIVE" ? "SUSPEND" : "REACTIVATE" : null }.OfType<string>().ToArray()
    };
}

public sealed class CustomerRecords(DbSession session, IDataScopeQuery scopes, ITransactionRunner tx,
    ICurrentUserProvider current, DomainEventPublisher events, EventMetadataFactory metadata)
{
    private const string Columns = "id,code,name,tax_code AS TaxCode,address,representative::text AS RepresentativeJson,contacts::text AS ContactsJson,status,status_reason AS StatusReason,owner_department_id AS OwnerDepartmentId,created_at AS CreatedAt,updated_at AS UpdatedAt,version";
    private static DomainException Error(string code, HttpStatusCode status, string message) => new(new ErrorCode(code, status, message));
    public static string Tax(string? raw)
    {
        var value = Regex.Replace(raw ?? "", @"[\s.]", "");
        if (!Regex.IsMatch(value, @"^[0-9]{10}(-[0-9]{3})?$")) throw Error("CUS_TAX_CODE_INVALID", HttpStatusCode.UnprocessableContent, "Tax code must have 10 digits or format 0101234567-001");
        return value;
    }
    private CommandDefinition Sql(string sql, object? args, CancellationToken ct) => new(sql, args, session.Transaction, cancellationToken: ct);
    public async Task<CustomerRow> Get(Guid id, CancellationToken ct, bool locked = false)
    {
        var dept = await scopes.DepartmentFilterAsync(current.Current(), ct);
        return await (await session.OpenAsync(ct)).QuerySingleOrDefaultAsync<CustomerRow>(Sql($"SELECT {Columns} FROM customer.customer WHERE id=@id AND (@dept::uuid IS NULL OR owner_department_id=@dept)" + (locked ? " FOR UPDATE" : ""), new { id, dept }, ct))
            ?? throw Error("CUS_NOT_FOUND", HttpStatusCode.NotFound, "Customer not found or outside your scope");
    }
    public async Task<object> List(string? q, string? status, int page, int size, CancellationToken ct)
    {
        if (status is not null && status is not ("ACTIVE" or "SUSPENDED")) throw new DomainException(SysErrorCode.SYS_VALIDATION, "Invalid customer status");
        var dept = await scopes.DepartmentFilterAsync(current.Current(), ct);
        var args = new { dept, q = string.IsNullOrWhiteSpace(q) ? null : "%" + q.Trim() + "%", status, offset = (long)page * size, size };
        const string where = " WHERE (@dept::uuid IS NULL OR owner_department_id=@dept) AND (@status::text IS NULL OR status=@status) AND (@q::text IS NULL OR name ILIKE @q OR code ILIKE @q OR tax_code ILIKE @q)";
        var conn = await session.OpenAsync(ct);
        var total = await conn.ExecuteScalarAsync<long>(Sql("SELECT count(*) FROM customer.customer" + where, args, ct));
        var rows = await conn.QueryAsync<CustomerRow>(Sql($"SELECT {Columns} FROM customer.customer" + where + " ORDER BY created_at DESC,id LIMIT @size OFFSET @offset", args, ct));
        return new { Items = rows.Select(r => r.View(current.Current())).ToList(), Total = total, Page = page, Size = size };
    }
    public async Task<bool> TaxExists(string tax, CancellationToken ct) => await (await session.OpenAsync(ct)).ExecuteScalarAsync<bool>(Sql("SELECT EXISTS(SELECT 1 FROM customer.customer WHERE tax_code=@tax)", new { tax }, ct));
    private static void Validate(CustomerInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Name)) throw new DomainException(SysErrorCode.SYS_VALIDATION, "Customer name is required");
        if (input.Contacts is { Count: > 0 } contacts && contacts.Count(c => c.Primary) != 1)
            throw Error("CUS_PRIMARY_CONTACT_REQUIRED", HttpStatusCode.UnprocessableContent, "Exactly one primary contact is required when contacts are supplied");
    }
    public Task<CustomerRow> Save(Guid? id, CustomerInput input, long? expected, CancellationToken ct) => tx.ExecuteAsync(async t =>
    {
        Validate(input);
        var actor = current.Current();
        var row = id is { } existing ? await Get(existing, t, true) : null;
        if (row is not null && expected is not null && row.Version != expected) throw Error("CUS_VERSION_CONFLICT", HttpStatusCode.Conflict, "Customer version changed; reload");
        if (row is null && actor.DepartmentId is null) throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "User must have a department");
        var tax = row?.TaxCode ?? Tax(input.TaxCode);
        if (row is null && await TaxExists(tax, t)) throw Error("CUS_TAX_CODE_DUPLICATE", HttpStatusCode.Conflict, "Tax code already exists");
        var conn = await session.OpenAsync(t);
        var cid = row?.Id ?? UuidV7.Next();
        var code = row?.Code ?? "KH" + (await conn.ExecuteScalarAsync<long>(Sql("SELECT nextval('customer.customer_code_seq')", null, t))).ToString("D6");
        var args = new
        {
            id = cid,
            code,
            name = input.Name!.Trim(),
            tax,
            input.Address,
            representative = JsonSerializer.Serialize(input.Representative ?? new(null, null), JsonConfig.Options),
            contacts = JsonSerializer.Serialize(input.Contacts ?? [], JsonConfig.Options),
            actor = actor.Id,
            dept = actor.DepartmentId
        };
        try
        {
            if (row is null) await conn.ExecuteAsync(Sql("""
                INSERT INTO customer.customer(id,code,name,tax_code,address,representative,contacts,owner_department_id,created_by,updated_by)
                VALUES(@id,@code,@name,@tax,@Address,@representative::jsonb,@contacts::jsonb,@dept,@actor,@actor)
                """, args, t));
            else await conn.ExecuteAsync(Sql("""
                UPDATE customer.customer SET name=@name,address=@Address,representative=@representative::jsonb,contacts=@contacts::jsonb,
                updated_at=now(),updated_by=@actor,version=version+1 WHERE id=@id
                """, args, t));
        }
        catch (PostgresException ex) when (ex.ConstraintName == "uq_customer_taxcode") { throw Error("CUS_TAX_CODE_DUPLICATE", HttpStatusCode.Conflict, "Tax code already exists"); }
        return await Get(cid, t);
    }, ct);
    public Task<CustomerRow> ChangeStatus(Guid id, string? reason, bool suspend, CancellationToken ct) => tx.ExecuteAsync(async t =>
    {
        var row = await Get(id, t, true);
        var note = reason?.Trim() ?? "";
        if (note.Length < (suspend ? 10 : 1)) throw Error("CUS_REASON_REQUIRED", HttpStatusCode.UnprocessableContent, suspend ? "Suspension reason requires at least 10 characters" : "Reactivation reason is required");
        if (row.Status != (suspend ? "ACTIVE" : "SUSPENDED")) throw Error("CUS_INVALID_STATE", HttpStatusCode.Conflict, "Customer is already in the requested state");
        await (await session.OpenAsync(t)).ExecuteAsync(Sql("UPDATE customer.customer SET status=@status,status_reason=@note,updated_at=now(),updated_by=@actor,version=version+1 WHERE id=@id", new { id, status = suspend ? "SUSPENDED" : "ACTIVE", note, actor = current.Current().Id }, t));
        if (suspend) await events.PublishAsync(new CustomerSuspended(metadata.Create(current.Current()), id, row.Code, note), t);
        return await Get(id, t);
    }, ct);
}

[ApiController, Route("api/v1/customers")]
public sealed class CustomerController(CustomerRecords records, ICurrentUserProvider current,
    IEnumerable<ICustomerOverviewContributor> contributors, IBusinessClock clock) : ControllerBase
{
    private CancellationToken Ct => HttpContext.RequestAborted;
    [HttpGet, RequirePermission("Customer.Read")]
    public Task<object> List([FromQuery] string? q, [FromQuery] string? status, [FromQuery] int page = 0, [FromQuery] int size = 20) => records.List(q, status, Math.Max(0, page), Math.Clamp(size, 1, 100), Ct);
    [HttpGet("{id:guid}"), RequirePermission("Customer.Read")]
    public async Task<object> Get(Guid id) { var r = await records.Get(id, Ct); Response.Headers.ETag = $"\"{r.Version}\""; return r.View(current.Current()); }
    [HttpGet("check-tax-code"), RequirePermission("Customer.Create")]
    public async Task<object> Check([FromQuery] string? taxCode) { var tax = CustomerRecords.Tax(taxCode); return new { TaxCode = tax, Exists = await records.TaxExists(tax, Ct) }; }
    [HttpPost, Idempotent, RequirePermission("Customer.Create")]
    public async Task<IActionResult> Create(CustomerInput input) { var r = await records.Save(null, input, null, Ct); Response.Headers.ETag = $"\"{r.Version}\""; return StatusCode(201, r.View(current.Current())); }
    [HttpPut("{id:guid}"), RequirePermission("Customer.Update")]
    public async Task<object> Update(Guid id, CustomerInput input, [FromHeader(Name = "If-Match")] string? tag)
    {
        long? version = null;
        if (tag is not null) { var v = tag.Trim(); if (v.Length < 3 || v[0] != '"' || v[^1] != '"' || !long.TryParse(v.AsSpan(1, v.Length - 2), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var parsed)) throw new DomainException(SysErrorCode.SYS_BAD_REQUEST, "Invalid If-Match"); version = parsed; }
        var r = await records.Save(id, input, version, Ct); Response.Headers.ETag = $"\"{r.Version}\""; return r.View(current.Current());
    }
    public sealed record StatusRequest(string? Reason);
    [HttpPost("{id:guid}/suspend"), Idempotent, RequirePermission("Customer.Suspend")]
    public async Task<IActionResult> Suspend(Guid id, StatusRequest body) => Ok((await records.ChangeStatus(id, body.Reason, true, Ct)).View(current.Current()));
    [HttpPost("{id:guid}/reactivate"), Idempotent, RequirePermission("Customer.Suspend")]
    public async Task<IActionResult> Reactivate(Guid id, StatusRequest body) => Ok((await records.ChangeStatus(id, body.Reason, false, Ct)).View(current.Current()));
    [HttpGet("{id:guid}/overview"), RequirePermission("Customer.Read")]
    public async Task<object> Overview(Guid id)
    {
        var row = await records.Get(id, Ct); var sections = new Dictionary<string, object>(); var warnings = new List<OverviewWarning>(); var unavailable = new List<string>();
        foreach (var c in contributors)
        {
            if (!current.Current().Permissions.Contains(c.RequiredPermission)) continue;
            var result = await c.ContributeAsync(id, clock.Today(), Ct); sections[c.Section] = result.Data; warnings.AddRange(result.Warnings);
        }
        if (current.Current().Permissions.Contains("PriceList.Read") && !sections.ContainsKey("priceLists")) unavailable.Add("priceLists");
        return new { Customer = new { row.Id, row.Code, row.Name, row.TaxCode, row.Status, row.StatusReason }, Sections = sections, Warnings = warnings, Unavailable = unavailable };
    }
}