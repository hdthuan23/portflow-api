using NodaTime;

namespace PortFlow.Pricing.Application;

public sealed record PriceListRow(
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
    long Version);

public sealed record PriceLineDto(
    string ServiceCode,
    string? ServiceName,
    decimal UnitPrice,
    string Uom,
    decimal MinQty,
    string? Note);

public sealed record PriceListDetail(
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
    string? Note,
    long Version,
    Instant CreatedAt,
    Instant? UpdatedAt,
    IReadOnlyList<PriceLineDto> Lines,
    object? Workflow,
    IReadOnlyList<string> AllowedActions);

public sealed record LineInput(
    string? ServiceCode,
    decimal UnitPrice,
    string? Uom,
    decimal MinQty,
    string? Note);

public sealed record CreatePriceListInput(
    string? Scope,
    Guid? ScopeId,
    string? ServiceType,
    string? Name,
    string? Currency,
    LocalDate ValidFrom,
    LocalDate? ValidTo,
    string? Note,
    IReadOnlyList<LineInput>? Lines);

public sealed record UpdatePriceListHeaderInput(
    string? Scope,
    Guid? ScopeId,
    string? ServiceType,
    string? Name,
    string? Currency,
    LocalDate ValidFrom,
    LocalDate? ValidTo,
    string? Note);

public sealed record OverlapResult(bool Ok, IReadOnlyList<string> Conflicts);
