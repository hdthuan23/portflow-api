# Volume module audit handover

## Code changed in the Volume work

- `src/Volume/PortFlow.Volume/VolumeController.cs` adds required idempotency handling to the write endpoints updated in the volume work.
- `src/Audit/PortFlow.Audit/AuditDomain.cs` and `AuditAppender` remain the shared append path used by Volume.
- Volume period/record/import services already call `IAuditAppender` inside their transaction. Import commit/discard and related changes retain those calls.

The CSV/XLSX import screen and API idempotency wiring are documented as Volume changes; they do not alter other modules.
