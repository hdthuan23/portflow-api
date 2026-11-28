# F11 contract reminder core — proposed integration contract

The original F11-S2 policy selected exact **30, 15 or 7 calendar day** milestones. Recovery V1 extends selection as described below. The scheduler uses the configured business timezone. F04 remains responsible for checking current contract status, signing, effective periods and extensions. Eligibility must be revalidated before publication.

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


## F11-S3-02B bounded recovery V1 (provisional)

The same worker job runs after a 30-second startup delay and keeps its 08:00 Vietnam cron. A scan uses one business date for the F04 query and revalidation. It reads eligible contracts expiring in 1–30 days through the public cursor API. Per contract it selects today's exact threshold or the most recent due threshold, up to seven calendar days late, inclusive.

The scan orders results by days late descending, then contract ID, and processes batches of 100. It starts further batches within the eight-minute scan budget and stops when the business date changes. The writer rechecks this guard after taking the parent lock and again before returning to the transaction runner for commit. Restart begins at the start of the live result set. A committed marker for the same expiry and a newer milestone suppresses an older milestone. Marker and outbox writes remain atomic.

There is no durable backlog. Results deferred by lack of time, cancellation, or a failed transaction can be found again only while eligible. Logs cover observed candidates, including out-of-window candidates and rollover among unattempted candidates. The counts cannot identify contracts outside F04's current candidate set or establish whether an out-of-window milestone was previously sent.

New publications carry actual days left at processing time. The original threshold remains part of the dedup key and is the notification fallback for legacy payloads without DaysLeft.
