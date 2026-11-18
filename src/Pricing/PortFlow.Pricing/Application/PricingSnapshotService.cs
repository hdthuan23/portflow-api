using System.Text.Json;

using NodaTime;

using PortFlow.Pricing.Api;
using PortFlow.Pricing.Domain;
using PortFlow.Pricing.Infrastructure;
using PortFlow.Shared.Config;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;

namespace PortFlow.Pricing.Application;

/// <summary>
/// Captures immutable price and tax snapshots for Billing within the caller's transaction,
/// acquires chain and row locks in deterministic order, and records usage evidence in <c>pricing.price_usage</c>.
/// </summary>
public sealed class PricingSnapshotService(
    IPricingResolver resolver,
    CatalogService catalog,
    PricingStore db,
    ITransactionRunner tx) : IPricingSnapshotService
{
    private sealed record ContractHeaderInfo(Guid Id, Guid CustomerId, string Status);

    private sealed record PriceListWindow(Guid Id, LocalDate ValidFrom, LocalDate? ValidTo);

    private sealed record UsageRow(
        Guid ContractId,
        LocalDate ValidFrom,
        LocalDate ValidTo,
        string[] RequestedServices);

    public async Task<IReadOnlyList<BillablePriceSnapshot>> CaptureAsync(
        Guid billingDocumentId,
        Guid contractId,
        IReadOnlyList<string> serviceCodes,
        LocalDate from,
        LocalDate to,
        CancellationToken ct = default)
    {
        tx.RequireTransaction();

        var requested = serviceCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        var existing = await LoadExistingUsageAsync(billingDocumentId, contractId, requested, from, to, ct);
        if (existing is not null)
            return existing;

        var contract = await LoadContractAsync(contractId, ct);
        if (contract is null || contract.Status != "ACTIVE")
            throw new DomainException(PricingErrorCode.ScopeTargetInvalid, "Chỉ được lập bảng thanh toán cho hợp đồng đang hiệu lực (ACTIVE).");

        var requestedCodes = requested.Length == 0
            ? (await LoadContractServicesAtAsync(contractId, to, ct)).ToArray()
            : requested;

        var serviceMap = await catalog.ByCodesAsync(requestedCodes, ct);
        var groups = (await catalog.GroupsAsync(ct)).ToDictionary(g => g.Code);

        var chains = new List<(string Scope, Guid? ScopeId, string ServiceType)>
        {
            ("GLOBAL", null, "*"),
        };
        foreach (var groupCode in serviceMap.Values.Select(s => s.GroupCode).Distinct())
        {
            chains.Add(("CONTRACT", contractId, groupCode));
            chains.Add(("CUSTOMER", contract.CustomerId, groupCode));
            if (groups.TryGetValue(groupCode, out var group))
                chains.Add(("SERVICE_GROUP", group.Id, groupCode));
        }

        // Acquire advisory chain locks in deterministic lexicographical order to prevent deadlocks with concurrent approvals.
        foreach (var chain in chains.OrderBy(c => $"{c.Scope}:{c.ScopeId}:{c.ServiceType}", StringComparer.Ordinal))
            await db.LockChainAsync(chain.Scope, chain.ScopeId, chain.ServiceType, ct);

        existing = await LoadExistingUsageAsync(billingDocumentId, contractId, requested, from, to, ct);
        if (existing is not null)
            return existing;

        var resolution = await resolver.ResolveAsync(contractId, requestedCodes, from, to, ct);
        if (resolution.Gaps.Count > 0)
        {
            throw new DomainException(
                PricingErrorCode.NoPrice,
                "Không thể chụp đơn giá khi còn khoảng thiếu giá trong kỳ thanh toán.",
                new Dictionary<string, object?> { ["gaps"] = resolution.Gaps });
        }

        var priceListIds = resolution.Segments.Select(s => s.PriceListId).Distinct().Order().ToArray();
        await db.LockRowsAsync(priceListIds, ct);

        // Revalidate each source price list after acquiring row locks so no concurrent supersede invalidated our segments.
        foreach (var group in resolution.Segments.GroupBy(s => s.PriceListId))
        {
            var source = await db.QuerySingleOrDefaultAsync<PriceListWindow>(
                "SELECT id, valid_from AS ValidFrom, valid_to AS ValidTo FROM pricing.price_list WHERE id = @id",
                new { id = group.Key },
                ct) ?? throw new DomainException(PricingErrorCode.NotFound, "Không tìm thấy bảng giá nguồn.");

            if (group.Any(s => s.From < source.ValidFrom || (source.ValidTo is not null && s.To > source.ValidTo)))
                throw new OptimisticLockingFailureException(typeof(PricingSnapshotService), group.Key);
        }

        var resolvedServiceCodes = resolution.Segments.Select(s => s.ServiceCode).Distinct().ToArray();
        await catalog.MarkReferencedAsync(resolvedServiceCodes, "BILLING", billingDocumentId, ct);

        var services = await catalog.ByCodesAsync(resolvedServiceCodes, ct);
        await resolver.MarkUsedAsync(priceListIds, to, ct);

        var captured = resolution.Segments
            .Select(seg => new BillablePriceSnapshot(
                seg,
                services[seg.ServiceCode].Name,
                services[seg.ServiceCode].DefaultTaxRate))
            .ToList();

        await db.ExecuteAsync(@"
            INSERT INTO pricing.price_usage(id, contract_id, customer_id, valid_from, valid_to, requested_services)
            VALUES(@billingDocumentId, @contractId, @customerId, @from, @to, @requested)",
            new { billingDocumentId, contractId, customerId = contract.CustomerId, from, to, requested },
            ct);

        await db.ExecuteAsync(@"
            INSERT INTO pricing.price_usage_segment(id, usage_id, price_list_id, service_code, scope, valid_from, valid_to, snapshot)
            SELECT gen_random_uuid(),
                   @billingDocumentId,
                   (s->'price'->>'priceListId')::uuid,
                   s->'price'->>'serviceCode',
                   s->'price'->>'scope',
                   (s->'price'->>'from')::date,
                   (s->'price'->>'to')::date,
                   s
            FROM jsonb_array_elements(@json::jsonb) s",
            new { billingDocumentId, json = JsonSerializer.Serialize(captured, JsonConfig.Options) },
            ct);

        return captured;
    }

    private async Task<IReadOnlyList<BillablePriceSnapshot>?> LoadExistingUsageAsync(
        Guid id,
        Guid contractId,
        string[] codes,
        LocalDate from,
        LocalDate to,
        CancellationToken ct)
    {
        var row = await db.QuerySingleOrDefaultAsync<UsageRow>(@"
            SELECT contract_id AS ContractId,
                   valid_from AS ValidFrom,
                   valid_to AS ValidTo,
                   requested_services AS RequestedServices
            FROM pricing.price_usage
            WHERE id = @id",
            new { id },
            ct);

        if (row is null)
            return null;

        if (row.ContractId != contractId || row.ValidFrom != from || row.ValidTo != to || !row.RequestedServices.SequenceEqual(codes))
            throw new DomainException(PricingErrorCode.UsageConflict, "Mã chứng từ thanh toán đã được ghi nhận với hợp đồng, kỳ hoặc dịch vụ khác.");

        var json = (await db.QueryAsync<string>(
            "SELECT jsonb_agg(snapshot ORDER BY service_code, valid_from)::text FROM pricing.price_usage_segment WHERE usage_id = @id",
            new { id },
            ct)).Single();

        return JsonSerializer.Deserialize<List<BillablePriceSnapshot>>(json, JsonConfig.Options)!;
    }

    private Task<ContractHeaderInfo?> LoadContractAsync(Guid contractId, CancellationToken ct) =>
        db.QuerySingleOrDefaultAsync<ContractHeaderInfo>(
            "SELECT id, customer_id AS CustomerId, status FROM contract.contract WHERE id = @contractId",
            new { contractId },
            ct);

    private Task<List<string>> LoadContractServicesAtAsync(Guid contractId, LocalDate atDate, CancellationToken ct) =>
        db.QueryAsync<string>(@"
            SELECT service_code
            FROM contract.contract_service
            WHERE contract_id = @contractId
              AND (valid_from IS NULL OR valid_from <= @atDate)
            ORDER BY service_code",
            new { contractId, atDate },
            ct);
}
