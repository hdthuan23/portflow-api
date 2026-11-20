using NodaTime;

using PortFlow.Contract.Domain;
namespace PortFlow.Contract.Application;

// Internal seam until the owning teams agree the public F04/F05 SPI. No production success adapter.
internal interface IPriceChangePreflight
{
    Task ValidateAsync(Guid contractId, Guid? addendumId, PriceChange changes, LocalDate effectiveFrom, CancellationToken ct);
}