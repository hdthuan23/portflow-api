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
    // Tìm kiếm theo groupCode, active, query
    Task<IReadOnlyList<ServiceItem>> ServicesAsync(
        string? groupCode = null,
        bool? active = null,
        string? q = null,
        CancellationToken ct = default);

    // Lấy thông tin 1 mã dịch vụ
    Task<ServiceItem?> ByCodeAsync(string code, CancellationToken ct = default);

    // Lấy danh sách mã dịch vụ
    Task<IReadOnlyDictionary<string, ServiceItem>> ByCodesAsync(
        IReadOnlyCollection<string> codes,
        CancellationToken ct = default);

    // Lấy đơn vị tính của mã dịch vụ
    Task<string> UomOfAsync(string code, CancellationToken ct = default);

    // Lấy danh sách các dịch vụ bắt buộc
    Task<IReadOnlyList<ServiceItem>> MandatoryServicesAsync(CancellationToken ct = default);
}
