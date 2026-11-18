using PortFlow.Pricing.Api;
using PortFlow.Pricing.Domain;
using PortFlow.Pricing.Infrastructure;
using PortFlow.Shared.Domain;

namespace PortFlow.Pricing.Application;

public sealed class CatalogService(PricingStore db) : IServiceCatalogQuery
{
    private const string ServiceSelect = """
        SELECT s.id,
               s.code,
               s.name,
               g.code AS GroupCode,
               s.uom,
               s.default_tax_rate AS DefaultTaxRate,
               s.mandatory_default AS MandatoryDefault,
               s.active
        FROM pricing.service s
        JOIN pricing.service_group g ON g.id = s.group_id
        """;

    public Task<List<ServiceGroup>> GroupsAsync(CancellationToken ct = default) =>
        db.QueryAsync<ServiceGroup>(
            "SELECT id, code, name, active FROM pricing.service_group ORDER BY code",
            ct: ct);

    public async Task<IReadOnlyList<ServiceItem>> ServicesAsync(
        string? groupCode = null,
        bool? active = null,
        string? q = null,
        CancellationToken ct = default)
    {
        var search = string.IsNullOrWhiteSpace(q) ? null : $"%{q.Trim()}%";
        return await db.QueryAsync<ServiceItem>($"""
            {ServiceSelect}
            WHERE (@groupCode::text IS NULL OR g.code = @groupCode)
              AND (@active::boolean IS NULL OR s.active = @active)
              AND (@search::text IS NULL OR s.code ILIKE @search OR s.name ILIKE @search)
            ORDER BY s.code
            """,
            new { groupCode, active, search },
            ct);
    }

    public async Task<ServiceItem?> ByCodeAsync(string code, CancellationToken ct = default) =>
        (await ByCodesAsync([code], ct)).GetValueOrDefault(code);

    public async Task<IReadOnlyDictionary<string, ServiceItem>> ByCodesAsync(
        IReadOnlyCollection<string> codes,
        CancellationToken ct = default)
    {
        if (codes.Count == 0)
            return new Dictionary<string, ServiceItem>();

        var rows = await db.QueryAsync<ServiceItem>(
            $"{ServiceSelect} WHERE s.code = ANY(@codes)",
            new { codes = codes.Distinct().ToArray() },
            ct);
        return rows.ToDictionary(s => s.Code);
    }

    public async Task<string> UomOfAsync(string code, CancellationToken ct = default) =>
        (await ByCodeAsync(code, ct))?.Uom
        ?? throw new DomainException(PricingErrorCode.NotFound, "Không tìm thấy dịch vụ.");

    public async Task<IReadOnlyList<ServiceItem>> MandatoryServicesAsync(CancellationToken ct = default) =>
        await db.QueryAsync<ServiceItem>(
            $"{ServiceSelect} WHERE s.active AND s.mandatory_default ORDER BY s.code",
            ct: ct);
}
