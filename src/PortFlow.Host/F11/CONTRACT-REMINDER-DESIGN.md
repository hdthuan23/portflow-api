# F11 contract reminder core — proposed integration contract

The pure `ContractReminderPolicy.EligibleReminder(contractId, effectiveTo, businessDate)` returns a `ContractReminderKey` only when `effectiveTo - businessDate` is exactly **30, 15 or 7 calendar days**. The scheduler passes `IBusinessClock.Today()` in the configured business timezone. A missed day is skipped, with no catch-up reminders. F04 remains responsible for checking current contract status, signing, effective periods and extensions. Eligibility must be revalidated before publication.

The idempotency identity is `(ContractId, EffectiveTo, ReminderThreshold)`. The writer commits at most one outbox publication per matching listener for a given tuple. An extension that changes `EffectiveTo` starts a new cycle even for the same contract and threshold. If an expiration date is changed back to an earlier value, the same tuple is reused and should remain deduplicated. The pure key itself does not guarantee delivery or uniqueness across processes.

## Contract reminder event

The internal `ContractExpiringSoon` event carries `EventMetadata`, `ContractId`, `ContractNumber`, `EffectiveTo`, `ReminderThreshold` and `OwnerId`. The owner is the latest F04 submitter or creator fallback. Metadata uses the system actor and the same event ID as the dedup row.

## F11-S2-01 candidate scan

- The job uses Shared's explicit-zone scheduling overload for 08:00 Asia/Ho_Chi_Minh. The host timezone does not affect the schedule.
- Each scan takes one date from the configured business clock, queries F04's public candidate API with inclusive bounds of business date +7 through +30, and follows its exclusive cursor through the final page.
- The job applies the existing exact-day policy to each candidate's effective expiry and returns distinct reminder keys for the scan. The F04 scan is live, so the results require revalidation before a future publish step.
- F05 retains ownership of price-list expiry.

## F11-S2-04 transactional writer

`ContractReminderWriter.TryPublishAsync` revalidates under the F04 parent lock, checks that the latest candidate still matches the scanned key, and claims the tuple in `scheduler.contract_reminder`. A successful claim writes the matching Shared outbox publication inside the same transaction. The writer rejects eligible attempts when no matching listener is registered. Shared dispatches after commit and can recover committed incomplete publications.

## F11-S2-05 F09 delivery

Both API and worker compositions register the F09 listener. It persists one notification per owner, source event and type. It writes NotificationCreated to Shared outbox only on a successful insert. The web Bell accepts the exact internal contract detail URL. The listener is available to both host roles.

## F11-S2-06 daily scheduling

The host registers one daily reminder job when Portflow:Api:Enabled is false and Portflow:Jobs:Enabled is true. These are the existing worker profile settings. API and combined development hosts skip this registration. Shared Scheduler takes the f11-contract-expiry-reminder database lock before invoking the job at 08:00 Asia/Ho_Chi_Minh (01:00 UTC).

The job passes one business date through discovery and all writer calls. It follows every discovery cursor before starting writes. Each writer call has its own Shared transaction. If a candidate fails, the job attempts the remaining keys, then raises an aggregate error for Shared to log. A same-day rerun recovers failed keys and skips committed ones. Shared does not automatically retry the daily job before its next cron occurrence. Its outbox recovery independently retries committed publications.
