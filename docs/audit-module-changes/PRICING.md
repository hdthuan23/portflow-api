# Pricing module audit handover

## Code changed

- `src/Pricing/PortFlow.Pricing/PortFlow.Pricing.csproj` references the Audit module.
- `src/Pricing/PortFlow.Pricing/Application/PriceListService.cs` writes shared audit records for price list creation, header edits, line replacement, and new-version creation.
- `src/Audit/PortFlow.Audit/AuditDomainEventListener.cs` synchronously maps existing submit, reject, effective, supersede, and expiry events.

## Business data recorded

Draft header/line changes include before/after snapshots. Lifecycle records identify price list code, scope, scope ID, service type, version, and effective dates where supplied by the event.

## Transaction behavior

Shared appender calls use the existing transaction. Pricing's existing `pricing.audit_history` records remain unchanged and continue to support its local history view.
