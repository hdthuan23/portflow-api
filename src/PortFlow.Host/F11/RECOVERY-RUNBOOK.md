# F11 Recovery V1 operational runbook

Recovery V1 is provisional and awaiting business approval. Use this procedure in an isolated environment with test contracts.

## Scheduling and recovery

- The worker-only profile registers one reminder job. Shared Scheduler waits 30 seconds after startup for the first invocation, then uses the 08:00 Asia/Ho_Chi_Minh cron. The startup timer substitutes for the first cron wait. A cron tick during a running invocation is not queued.
- Shared takes the same database lease for startup and cron. A competing instance may skip its attempt if the lease is held. An abrupt process exit can leave the lease until its expiry. Check the lock named `f11-contract-expiry-reminder` in `shared.shedlock`; let the lease lapse naturally.
- Discovery reads all F04 pages before writes so urgency is global. Writes are grouped in batches of 100. The scan stops starting work when the eight-minute budget expires or the Vietnam business date changes. An in-flight database operation can return after the budget; writer checks after revalidation and before handing the transaction back for commit.
- Up to seven calendar days late are eligible. The most recent due milestone wins per current expiry cycle. The run has no saved cursor or backlog; candidates still unprocessed after the window can expire unsent.

## Diagnose a run

1. Find **Contract reminder run started** and **ended** by `ReminderRunId`. Inspect `BusinessDate`, `DurationMs` and `Outcome`: `completed`, `candidate_failures`, `scan_failed`, `time_budget_exhausted`, `business_date_changed` or `cancelled`. A hard crash may leave only the start record.
2. `Examined` counts rows returned by F04, including repeated rows if the live result changes. `Committed` counts successful marker/outbox transactions; `Recovered` is the late subset. `Skipped` combines already committed, superseded and revalidation-ineligible keys. `Failed` counts candidate exceptions; a discovery failure instead sets `scan_failed`. `UnprocessedObserved` excludes failed attempts and only covers eligible items discovered so far. If `DiscoveryComplete=false`, no writes were started and the total remaining is unknown.
3. `OutsideWindow` counts observed rows with no current eligible milestone, regardless of historical delivery. `ExpiredOnRollover` estimates unprocessed selected keys that lost eligibility at midnight. Neither counter measures all unsent reminders.
4. Find persistent failures by contract ID, threshold, run ID, error class and SQLSTATE. Inspect the corresponding record and DB diagnostics with approved access. Candidate logs omit contract names, recipients and provider error messages.
5. If committed count is zero, check worker-only settings, the lease, business date, F04 eligibility, out-of-window and skip counts. If a marker exists but Bell is empty, use its event ID to inspect Shared Outbox completion and then F09 persistence/realtime.

## Safe rerun

Before commit, the transaction rolls back the marker and publication together. After addressing the cause, allow the next scheduled run or, in the isolated environment, restart the worker once and let the startup invocation run under the normal lease. Confirm the earlier run ended or let its lease lapse first. Start from current business date. Do not delete markers, adjust the system clock, or reset lease rows to force a send.

After commit, use Shared Outbox's existing inspection and resubmission procedure for incomplete publications. It retries the stored event identity. A scan rerun skips the committed key; F09 also deduplicates repeated source delivery. Check that the source event maps to one Bell row and that its notification ID has one NotificationCreated publication.

Business sign-off is still needed for the seven-day window, startup catch-up, how multiple missed milestones are treated, and accepting the risk of unsent reminders after time or window exhaustion.
