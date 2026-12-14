# Identity and authorization audit handover

## Code changed

No Identity source file was changed. Authorization-denial recording was already connected to the Audit module through `IAuthorizationDenialRecorder` and remains enabled.

## Integration change

Workflow denied-action events now also reach the shared audit chain in their dedicated denial transaction. This records the workflow step, actor, and denial reason while preserving the existing rule that a rejected attempt is not lost when its main request rolls back.
