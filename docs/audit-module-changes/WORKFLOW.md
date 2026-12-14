# Workflow module audit handover

## Code changed

No Workflow source file or public event contract was changed. Workflow is integrated through the Shared inline-event hook and the Audit event mappings.

## Covered events

Step assignment/completion, document approval/rejection, revision request, workflow cancellation, and denied actions are projected to the shared audit chain. The denied-action path continues to use its separate transaction so a denied attempt survives rollback of the attempted business action.

## Transaction behavior

Normal workflow action records are appended in the transaction that publishes their domain events. The denied-action audit is atomic with its dedicated denial-event transaction.
