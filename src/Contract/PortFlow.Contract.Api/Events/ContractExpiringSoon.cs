using NodaTime;
using PortFlow.Shared.Events;

namespace PortFlow.Contract.Api.Events;

public sealed record ContractExpiringSoon(
    EventMetadata Metadata,
    Guid ContractId,
    string ContractNumber,
    LocalDate EffectiveTo,
    int ReminderThreshold,
    Guid OwnerId) : IDomainEvent;
