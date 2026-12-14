# Contract module audit handover

## Code changed

- `src/Contract/PortFlow.Contract/PortFlow.Contract.csproj` references the Audit module.
- `src/Contract/PortFlow.Contract/Application/ContractCommandService.cs` writes same-transaction audit records for contract create, update, delete, clone, and metadata patch operations.
- `src/Contract/PortFlow.Contract/Application/AddendumCommandService.cs` writes same-transaction records for addendum create, update, and cancel operations.
- `src/Audit/PortFlow.Audit/AuditDomainEventListener.cs` maps existing published contract/addendum lifecycle events synchronously through the Shared event publisher.

## Business data recorded

Draft changes include before/after snapshots. Lifecycle events cover submission, approval, activation, cancellation, expiry, addendum submission/approval, and addendum becoming effective. Addendum records are grouped under their parent contract root.

## Transaction behavior

Appender calls join the current `DbSession` transaction. Failure to write audit rolls back the source operation.
