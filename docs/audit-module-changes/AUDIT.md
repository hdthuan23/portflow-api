# Audit module handover

## Code changed

- `src/Audit/PortFlow.Audit/AuditDomain.cs` accepts source event IDs, includes them in the hash-chained payload, and suppresses duplicate event projections.
- `src/Audit/PortFlow.Audit/AuditDomainEventListener.cs` maps Contract, Addendum, Pricing, ESign, and Workflow events into shared audit entries.
- `src/Audit/PortFlow.Audit/AuditModule.cs` registers the mappings for both inline same-transaction execution and outbox retry compatibility.
- `src/Audit/PortFlow.Audit/PortFlow.Audit.csproj` references public API projects only; it does not depend on feature implementations.
- `db/migration/V2026_12_14_0900__audit_event_dedup_index.sql` creates the event ID lookup index.

## Guarantees

Newly published domain events are appended before the source transaction commits. Duplicate outbox deliveries do not create a second chain entry. Existing direct Volume/Billing appends remain transactional.
