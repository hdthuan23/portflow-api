# Shared audit integration

## Code changed

- `src/PortFlow.Shared/Events/IInlineDomainEventListener.cs` defines the in-transaction listener contract.
- `src/PortFlow.Shared/Events/DomainEventPublisher.cs` invokes matching inline listeners before writing the event publication and before the source transaction commits.
- `src/Audit/PortFlow.Audit/AuditDomainEventListener.cs` projects registered business events to the shared audit chain.
- `src/Audit/PortFlow.Audit/AuditModule.cs` registers inline projections and keeps the existing outbox listeners for pending publications.
- `src/Audit/PortFlow.Audit/AuditDomain.cs` stores the source event ID and ignores a retried projection already written to the audit chain.
- `db/migration/V2026_12_14_0900__audit_event_dedup_index.sql` adds the lookup index used by duplicate prevention.

## Transaction behavior

For newly published events, an audit write failure aborts the source transaction. The existing outbox delivery remains at-least-once; its later projection is a no-op when the inline record already exists. Existing pending publications can still be delivered after deployment.

## Event coverage

Contract, addendum, pricing, signing, workflow decisions, and denied workflow actions are mapped by `AuditDomainEventListener<TEvent>`. Volume and Billing keep their direct audit calls. Event mappings use the published event's actor, correlation ID, entity/root identity, and source event ID.
