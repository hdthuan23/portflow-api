using System.Net;

using NodaTime;

using PortFlow.Identity.Api;
using PortFlow.Pricing.Api;
using PortFlow.Pricing.Domain;
using PortFlow.Pricing.Infrastructure;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Security;
using PortFlow.Shared.Web;

namespace PortFlow.Pricing.Application;

public sealed class PriceListService(
    PricingStore db,
    IServiceCatalogQuery catalog,
    ITransactionRunner tx,
    ICurrentUserProvider users,
    IClock clock)
{
    private static readonly HashSet<string> ValidScopes = ["CONTRACT", "CUSTOMER", "SERVICE_GROUP", "GLOBAL"];
    private static readonly HashSet<string> ValidCurrencies = ["VND", "USD"];
    private static readonly HashSet<string> StandardScopes = ["GLOBAL", "SERVICE_GROUP"];

    private sealed record PriceListHeaderRow(
        Guid Id,
        string Code,
        string Scope,
        Guid? ScopeId,
        string ServiceType,
        string Name,
        int ListVersion,
        int RevisionNumber,
        string Currency,
        string Status,
        LocalDate ValidFrom,
        LocalDate? ValidTo,
        bool UsedInBilling,
        LocalDate? BilledThrough,
        Guid? PreviousVersionId,
        Guid? SupersededById,
        Guid? SourceAddendumId,
        Guid? OwnerDepartmentId,
        Guid? CreatedBy,
        string? Note,
        long Version,
        Instant CreatedAt,
        Instant? UpdatedAt);

    public async Task<PageResponse<PriceListRow>> ListAsync(
        string? scope,
        Guid? scopeId,
        string? serviceType,
        string? status,
        LocalDate? validAt,
        bool latestOnly,
        int page,
        int size,
        CancellationToken ct = default)
    {
        page = Math.Max(0, page);
        size = Math.Clamp(size, 1, 100);

        var user = users.Current();
        var restrictedDept = GetRestrictedDepartment(user);

        var baseCte = latestOnly
            ? @"WITH source AS (
                    SELECT DISTINCT ON (scope, scope_key, service_type) *
                    FROM pricing.price_list
                    ORDER BY scope, scope_key, service_type, list_version DESC
                )"
            : "WITH source AS (SELECT * FROM pricing.price_list)";

        var where = @"
            WHERE (@scope::text IS NULL OR scope = @scope)
              AND (@scopeId::uuid IS NULL OR scope_id = @scopeId)
              AND (@serviceType::text IS NULL OR service_type = @serviceType)
              AND (@status::text IS NULL OR status = @status)
              AND (@validAt::date IS NULL OR (valid_from <= @validAt AND (valid_to IS NULL OR valid_to >= @validAt)))
              AND (@restrictedDept::uuid IS NULL OR scope IN ('GLOBAL', 'SERVICE_GROUP')
                   OR owner_department_id IS NULL OR owner_department_id = @restrictedDept)";

        var args = new { scope, scopeId, serviceType, status, validAt, restrictedDept, limit = size, offset = page * size };

        var total = (await db.QueryAsync<long>($"{baseCte} SELECT count(*) FROM source {where}", args, ct)).Single();
        var items = await db.QueryAsync<PriceListRow>($@"
            {baseCte}
            SELECT id, code, scope, scope_id AS ScopeId, service_type AS ServiceType, name,
                   list_version AS ListVersion, revision_number AS RevisionNumber, currency, status,
                   valid_from AS ValidFrom, valid_to AS ValidTo, used_in_billing AS UsedInBilling, version
            FROM source
            {where}
            ORDER BY created_at DESC, code DESC
            LIMIT @limit OFFSET @offset",
            args,
            ct);

        return PageResponse<PriceListRow>.Of(items, total, page, size);
    }

    public async Task<PriceListDetail> GetAsync(Guid id, CancellationToken ct = default)
    {
        var row = await LoadHeaderAsync(id, locked: false, ct);
        EnsureCanRead(row);
        return await BuildDetailAsync(row, ct);
    }

    public Task<PriceListDetail> CreateAsync(CreatePriceListInput input, CancellationToken ct = default) =>
        tx.ExecuteAsync(async token =>
        {
            var user = users.Current();
            var scope = ValidateHeaderInputs(
                input.Scope,
                input.ScopeId,
                input.ServiceType,
                input.Name,
                input.Currency,
                input.ValidFrom,
                input.ValidTo,
                user);

            await EnsureScopeTargetExistsAsync(scope.Scope, scope.ScopeId, scope.ServiceType, token);

            var lines = await ValidateLinesAsync(scope.Scope, scope.ServiceType, input.Lines ?? [], token);
            var id = Guid.CreateVersion7();
            var seq = (await db.QueryAsync<long>("SELECT nextval('pricing.price_list_code_seq')", ct: token)).Single();
            var year = clock.GetCurrentInstant().InUtc().Year;
            var code = $"BG-{year}-{seq:D6}";

            await db.ExecuteAsync(@"
                INSERT INTO pricing.price_list(
                    id, code, scope, scope_id, service_type, name, list_version, revision_number,
                    currency, status, valid_from, valid_to, owner_department_id, note, created_by)
                VALUES(
                    @id, @code, @Scope, @ScopeId, @ServiceType, @Name, 1, 0,
                    @Currency, 'DRAFT', @ValidFrom, @ValidTo, @deptId, @Note, @actor)",
                new
                {
                    id,
                    code,
                    scope.Scope,
                    scope.ScopeId,
                    scope.ServiceType,
                    scope.Name,
                    scope.Currency,
                    input.ValidFrom,
                    input.ValidTo,
                    deptId = user.DepartmentId,
                    Note = input.Note?.Trim(),
                    actor = user.Id,
                },
                token);

            await InsertLinesAsync(id, lines, token);
            var created = await LoadHeaderAsync(id, locked: false, token);
            return await BuildDetailAsync(created, token);
        }, ct);

    public Task<PriceListDetail> UpdateHeaderAsync(
        Guid id,
        long expectedVersion,
        UpdatePriceListHeaderInput input,
        CancellationToken ct = default) =>
        tx.ExecuteAsync(async token =>
        {
            var user = users.Current();
            var existing = await LoadHeaderAsync(id, locked: true, token);
            EnsureCanEdit(existing, expectedVersion, user);

            var validated = ValidateHeaderInputs(
                input.Scope ?? existing.Scope,
                input.Scope == "GLOBAL" ? null : (input.ScopeId ?? existing.ScopeId),
                input.ServiceType ?? existing.ServiceType,
                input.Name,
                input.Currency ?? existing.Currency,
                input.ValidFrom,
                input.ValidTo,
                user);

            // Series identity (scope, scopeId, serviceType, currency) is immutable once created.
            if (validated.Scope != existing.Scope
                || validated.ScopeId != existing.ScopeId
                || validated.ServiceType != existing.ServiceType
                || validated.Currency != existing.Currency)
            {
                throw new DomainException(PricingErrorCode.ScopeInvalid, "Không được thay đổi phạm vi, đối tượng, nhóm dịch vụ hoặc tiền tệ của bảng giá.");
            }

            await db.ExecuteAsync(@"
                UPDATE pricing.price_list
                SET name = @Name,
                    valid_from = @ValidFrom,
                    valid_to = @ValidTo,
                    note = @Note,
                    updated_at = now(),
                    updated_by = @actor,
                    version = version + 1
                WHERE id = @id",
                new
                {
                    id,
                    validated.Name,
                    input.ValidFrom,
                    input.ValidTo,
                    Note = input.Note?.Trim(),
                    actor = user.Id,
                },
                token);

            var updated = await LoadHeaderAsync(id, locked: false, token);
            return await BuildDetailAsync(updated, token);
        }, ct);

    public Task<PriceListDetail> ReplaceLinesAsync(
        Guid id,
        long expectedVersion,
        IReadOnlyList<LineInput> inputs,
        CancellationToken ct = default) =>
        tx.ExecuteAsync(async token =>
        {
            var user = users.Current();
            var existing = await LoadHeaderAsync(id, locked: true, token);
            EnsureCanEdit(existing, expectedVersion, user);

            var lines = await ValidateLinesAsync(existing.Scope, existing.ServiceType, inputs, token);

            await db.ExecuteAsync("DELETE FROM pricing.price_list_line WHERE price_list_id = @id", new { id }, token);
            await InsertLinesAsync(id, lines, token);
            await db.ExecuteAsync(
                "UPDATE pricing.price_list SET updated_at = now(), updated_by = @actor, version = version + 1 WHERE id = @id",
                new { id, actor = user.Id },
                token);

            var updated = await LoadHeaderAsync(id, locked: false, token);
            return await BuildDetailAsync(updated, token);
        }, ct);

    public async Task<OverlapResult> OverlapCheckAsync(
        string scope,
        Guid? scopeId,
        string serviceType,
        LocalDate validFrom,
        LocalDate? validTo,
        Guid? excludeId,
        CancellationToken ct = default)
    {
        if (!ValidScopes.Contains(scope))
            throw new DomainException(PricingErrorCode.ScopeInvalid, "Phạm vi bảng giá không hợp lệ.");
        if (validTo is not null && validFrom > validTo)
            throw new DomainException(PricingErrorCode.InvalidRange, "Ngày bắt đầu hiệu lực không được lớn hơn ngày kết thúc.");

        var normalizedScopeId = scope == "GLOBAL" ? (Guid?)null : scopeId;
        var normalizedType = scope == "GLOBAL" ? "*" : serviceType;

        var conflicts = await db.QueryAsync<string>(@"
            SELECT code
            FROM pricing.price_list
            WHERE scope = @scope
              AND scope_key = COALESCE(@normalizedScopeId, '00000000-0000-0000-0000-000000000000'::uuid)
              AND service_type = @normalizedType
              AND status IN ('APPROVED', 'EFFECTIVE', 'SUPERSEDED', 'EXPIRED')
              AND (@excludeId::uuid IS NULL OR id <> @excludeId)
              AND daterange(valid_from, valid_to, '[]') && daterange(@validFrom, @validTo, '[]')
            ORDER BY valid_from",
            new { scope, normalizedScopeId, normalizedType, validFrom, validTo, excludeId },
            ct);

        return new OverlapResult(conflicts.Count == 0, conflicts);
    }

    private async Task<PriceListHeaderRow> LoadHeaderAsync(Guid id, bool locked, CancellationToken ct)
    {
        var sql = @"
            SELECT id, code, scope, scope_id AS ScopeId, service_type AS ServiceType, name,
                   list_version AS ListVersion, revision_number AS RevisionNumber, currency, status,
                   valid_from AS ValidFrom, valid_to AS ValidTo, used_in_billing AS UsedInBilling,
                   billed_through AS BilledThrough, previous_version_id AS PreviousVersionId,
                   superseded_by_id AS SupersededById, source_addendum_id AS SourceAddendumId,
                   owner_department_id AS OwnerDepartmentId, created_by AS CreatedBy, note, version,
                   created_at AS CreatedAt, updated_at AS UpdatedAt
            FROM pricing.price_list
            WHERE id = @id" + (locked ? " FOR UPDATE" : "");

        return await db.QuerySingleOrDefaultAsync<PriceListHeaderRow>(sql, new { id }, ct)
            ?? throw new DomainException(PricingErrorCode.NotFound, "Không tìm thấy bảng giá.");
    }

    private async Task<PriceListDetail> BuildDetailAsync(PriceListHeaderRow row, CancellationToken ct)
    {
        var lines = await db.QueryAsync<PriceLineDto>(@"
            SELECT l.service_code AS ServiceCode,
                   s.name AS ServiceName,
                   l.unit_price AS UnitPrice,
                   l.uom,
                   l.min_qty AS MinQty,
                   l.note
            FROM pricing.price_list_line l
            LEFT JOIN pricing.service s ON s.code = l.service_code
            WHERE l.price_list_id = @id
            ORDER BY l.service_code",
            new { row.Id },
            ct);

        return new PriceListDetail(
            row.Id,
            row.Code,
            row.Scope,
            row.ScopeId,
            row.ServiceType,
            row.Name,
            row.ListVersion,
            row.RevisionNumber,
            row.Currency,
            row.Status,
            row.ValidFrom,
            row.ValidTo,
            row.UsedInBilling,
            row.BilledThrough,
            row.PreviousVersionId,
            row.SupersededById,
            row.SourceAddendumId,
            row.OwnerDepartmentId,
            row.Note,
            row.Version,
            row.CreatedAt,
            row.UpdatedAt,
            lines,
            Workflow: null,
            ComputeAllowedActions(row, users.Current()));
    }

    private async Task EnsureScopeTargetExistsAsync(string scope, Guid? scopeId, string serviceType, CancellationToken ct)
    {
        if (scope == "GLOBAL")
            return;

        if (scope == "SERVICE_GROUP")
        {
            var matched = await db.QuerySingleOrDefaultAsync<string>(
                "SELECT code FROM pricing.service_group WHERE id = @scopeId AND active",
                new { scopeId },
                ct);
            if (matched is null || matched != serviceType)
                throw new DomainException(PricingErrorCode.ScopeInvalid, "Nhóm dịch vụ không tồn tại hoặc không khớp serviceType.");
            return;
        }

        // For non-GLOBAL scopes, verify serviceType is a valid active group code.
        var groupExists = await db.QuerySingleOrDefaultAsync<int?>(
            "SELECT 1 FROM pricing.service_group WHERE code = @serviceType AND active",
            new { serviceType },
            ct);
        if (groupExists is null)
            throw new DomainException(PricingErrorCode.ScopeInvalid, "Nhóm dịch vụ áp dụng (serviceType) không hợp lệ.");
    }

    private sealed record ValidatedHeader(string Scope, Guid? ScopeId, string ServiceType, string Name, string Currency);

    private static ValidatedHeader ValidateHeaderInputs(
        string? rawScope,
        Guid? scopeId,
        string? rawServiceType,
        string? rawName,
        string? rawCurrency,
        LocalDate validFrom,
        LocalDate? validTo,
        ICurrentUser user)
    {
        var scope = rawScope?.Trim() ?? "";
        if (!ValidScopes.Contains(scope))
            throw new DomainException(PricingErrorCode.ScopeInvalid, "Phạm vi bảng giá không hợp lệ.");

        if (StandardScopes.Contains(scope) && !user.Permissions.Contains("Pricing.ManageStandard") && !user.Roles.Contains("ADMIN"))
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Bạn không có quyền quản lý bảng giá chuẩn (GLOBAL/SERVICE_GROUP).");

        var serviceType = rawServiceType?.Trim() ?? "";
        if (scope == "GLOBAL")
        {
            if (scopeId is not null || serviceType != "*")
                throw new DomainException(PricingErrorCode.ScopeInvalid, "Bảng giá GLOBAL phải có scopeId = null và serviceType = '*'.");
        }
        else
        {
            if (scopeId is null || string.IsNullOrEmpty(serviceType))
                throw new DomainException(PricingErrorCode.ScopeInvalid, "Bảng giá ngoài GLOBAL phải chỉ rõ scopeId và serviceType.");
        }

        var name = rawName?.Trim();
        if (string.IsNullOrEmpty(name) || name.Length > 255)
            throw new DomainException(SysErrorCode.SYS_VALIDATION, "Tên bảng giá không hợp lệ.");

        var currency = rawCurrency?.Trim().ToUpperInvariant() ?? "VND";
        if (!ValidCurrencies.Contains(currency))
            throw new DomainException(SysErrorCode.SYS_VALIDATION, "Tiền tệ chỉ hỗ trợ VND hoặc USD.");

        if (validTo is not null && validFrom > validTo)
            throw new DomainException(PricingErrorCode.InvalidRange, "Ngày bắt đầu hiệu lực không được lớn hơn ngày kết thúc.");

        return new ValidatedHeader(scope, scopeId, serviceType, name, currency);
    }

    private async Task<List<LineInput>> ValidateLinesAsync(
        string scope,
        string serviceType,
        IReadOnlyList<LineInput> inputs,
        CancellationToken ct)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var normalized = new List<LineInput>(inputs.Count);

        foreach (var line in inputs)
        {
            var code = line.ServiceCode?.Trim();
            if (string.IsNullOrEmpty(code))
                throw new DomainException(SysErrorCode.SYS_VALIDATION, "Mã dịch vụ trên dòng bảng giá không được trống.");
            if (!seen.Add(code))
                throw new DomainException(PricingErrorCode.DuplicateLine, $"Dịch vụ '{code}' bị lặp trong bảng giá.");
            if (line.UnitPrice < 0 || line.MinQty < 0)
                throw new DomainException(SysErrorCode.SYS_VALIDATION, "Đơn giá và sản lượng tối thiểu không được âm.");

            normalized.Add(line with { ServiceCode = code, Uom = line.Uom?.Trim(), Note = line.Note?.Trim() });
        }

        if (normalized.Count == 0)
            return normalized;

        var catalogItems = await catalog.ByCodesAsync(seen, ct);
        foreach (var line in normalized)
        {
            if (!catalogItems.TryGetValue(line.ServiceCode!, out var svc) || !svc.Active)
                throw new DomainException(PricingErrorCode.ServiceInactive, $"Dịch vụ '{line.ServiceCode}' không tồn tại hoặc đã ngưng sử dụng.");
            if (!string.Equals(line.Uom, svc.Uom, StringComparison.Ordinal))
                throw new DomainException(PricingErrorCode.LineUomMismatch, $"Đơn vị tính của '{line.ServiceCode}' phải là '{svc.Uom}'.");
            if (scope != "GLOBAL" && !string.Equals(svc.GroupCode, serviceType, StringComparison.Ordinal))
                throw new DomainException(PricingErrorCode.ServiceNotInGroup, $"Dịch vụ '{line.ServiceCode}' không thuộc nhóm '{serviceType}'.");
        }

        return normalized;
    }

    private async Task InsertLinesAsync(Guid priceListId, IReadOnlyList<LineInput> lines, CancellationToken ct)
    {
        foreach (var line in lines)
        {
            await db.ExecuteAsync(@"
                INSERT INTO pricing.price_list_line(id, price_list_id, service_code, unit_price, uom, min_qty, note)
                VALUES(@id, @priceListId, @ServiceCode, @UnitPrice, @Uom, @MinQty, @Note)",
                new
                {
                    id = Guid.CreateVersion7(),
                    priceListId,
                    line.ServiceCode,
                    line.UnitPrice,
                    line.Uom,
                    line.MinQty,
                    line.Note,
                },
                ct);
        }
    }

    private void EnsureCanRead(PriceListHeaderRow row)
    {
        var restrictedDept = GetRestrictedDepartment(users.Current());
        if (restrictedDept is not null
            && !StandardScopes.Contains(row.Scope)
            && row.OwnerDepartmentId is not null
            && row.OwnerDepartmentId != restrictedDept)
        {
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Bạn không có quyền xem bảng giá của phòng ban khác.");
        }
    }

    private static void EnsureCanEdit(PriceListHeaderRow row, long expectedVersion, ICurrentUser user)
    {
        if (row.UsedInBilling)
            throw new DomainException(PricingErrorCode.UsedInBilling, "Bảng giá đã dùng lập bảng thanh toán, không được chỉnh sửa.");
        if (row.Status != "DRAFT")
            throw new DomainException(PricingErrorCode.NotEditable, "Chỉ được chỉnh sửa bảng giá ở trạng thái DRAFT.");

        var restrictedDept = GetRestrictedDepartment(user);
        if (restrictedDept is not null
            && !StandardScopes.Contains(row.Scope)
            && row.OwnerDepartmentId is not null
            && row.OwnerDepartmentId != restrictedDept)
        {
            throw new DomainException(SysErrorCode.SYS_FORBIDDEN, "Chỉ nhân viên cùng phòng ban mới được sửa bảng giá này.");
        }

        if (row.Version != expectedVersion)
            throw new DomainException(SysErrorCode.SYS_CONCURRENT_MODIFICATION, "Bảng giá đã bị thay đổi bởi người khác, vui lòng tải lại.");
    }

    private static Guid? GetRestrictedDepartment(ICurrentUser user)
    {
        if (user.IsSystem || user.Roles.Contains("ADMIN") || user.Roles.Contains("DIRECTOR") || user.Roles.Contains("ACCOUNTANT"))
            return null;
        return user.DepartmentId;
    }

    private static IReadOnlyList<string> ComputeAllowedActions(PriceListHeaderRow row, ICurrentUser user)
    {
        var actions = new List<string>();
        var canCreate = user.Permissions.Contains(Permission.PRICE_LIST_CREATE);
        var canSubmit = user.Permissions.Contains(Permission.PRICE_LIST_SUBMIT);

        if (row.Status == "DRAFT" && !row.UsedInBilling)
        {
            if (canCreate)
            {
                actions.Add("UPDATE");
                if (row.PreviousVersionId is null)
                    actions.Add("CANCEL");
            }
            if (canSubmit)
                actions.Add("SUBMIT");
        }
        else if (row.Status == "REJECTED" && canCreate)
        {
            actions.Add("REVISE");
        }
        else if (row.Status is "APPROVED" or "EFFECTIVE" && canCreate)
        {
            actions.Add("NEW_VERSION");
        }

        return actions;
    }
}
