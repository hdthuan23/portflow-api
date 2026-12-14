# ESign module audit handover

## Code changed

- `src/ESign/PortFlow.ESign/PortFlow.ESign.csproj` references the Audit module.
- `src/ESign/PortFlow.ESign/Application/SigningService.cs` writes shared audit records for user cancellation and manual retry.
- `src/Audit/PortFlow.Audit/AuditDomainEventListener.cs` synchronously maps signing started, completed, failed, and manual-retry-required events.

## Business data recorded

Records identify the signing session and the source document root. Cancellation captures the prior and next session state and reason. Retry captures the attempt and next retry time.

## Transaction behavior

Session changes and shared audit writes commit or roll back together. Signing events published from worker transactions are audited in those same transactions.
