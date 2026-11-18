using NodaTime;

namespace PortFlow.Pricing.Api;

public sealed record ServiceGroup(Guid Id, string Code, string Name, bool Active);

public sealed record ServiceItem(
    Guid Id,
    string Code,
    string Name,
    string GroupCode,
    string Uom,
    decimal DefaultTaxRate,
    bool MandatoryDefault,
    bool Active);

/// <summary>
/// Public read-only catalog contract shared with Contract, Volume, and Billing modules.
/// </summary>
public interface IServiceCatalogQuery
{
    Task<IReadOnlyList<ServiceItem>> ServicesAsync(
        string? groupCode = null,
        bool? active = null,
        string? q = null,
        CancellationToken ct = default);

    Task<ServiceItem?> ByCodeAsync(string code, CancellationToken ct = default);

    Task<IReadOnlyDictionary<string, ServiceItem>> ByCodesAsync(
        IReadOnlyCollection<string> codes,
        CancellationToken ct = default);

    Task<string> UomOfAsync(string code, CancellationToken ct = default);

    Task<IReadOnlyList<ServiceItem>> MandatoryServicesAsync(CancellationToken ct = default);
}

public sealed record PriceSegment(
    string ServiceCode,
    LocalDate From,
    LocalDate To,
    decimal UnitPrice,
    string Currency,
    string Uom,
    decimal MinQty,
    Guid PriceListId,
    int PriceListVersion,
    string Scope,
    Guid? SourceAddendumId);

public sealed record PriceGap(string ServiceCode, LocalDate From, LocalDate To);

public sealed record Resolution(IReadOnlyList<PriceSegment> Segments, IReadOnlyList<PriceGap> Gaps);

/// <summary>
/// Public price resolution contract for Billing and preview queries.
/// </summary>
public interface IPricingResolver
{
    Task<Resolution> ResolveAsync(
        Guid contractId,
        IReadOnlyList<string> serviceCodes,
        LocalDate from,
        LocalDate to,
        CancellationToken ct = default);
}
