using PortFlow.Shared.Events;
namespace PortFlow.Customer.Api.Events;

[Externalized("portflow.events::customer.customer-suspended")]
public sealed record CustomerSuspended(EventMetadata Metadata, Guid CustomerId, string Code, string Reason) : IDomainEvent;