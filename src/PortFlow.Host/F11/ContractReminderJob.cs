using NodaTime;
using PortFlow.Contract.Api;
using PortFlow.Shared.Scheduling;
using PortFlow.Shared.Time;

namespace PortFlow.Host.F11;

/// <summary>Publishes reminders for eligible F04 contracts on the current business date.</summary>
public sealed class ContractReminderJob(IBusinessClock clock, IContractQuery contracts, IContractReminderWriter writer) : IScheduledJob
{
    public const string DailyCron = "0 0 8 * * *";
    private const int PageSize = 100;

    public string Name => "f11-contract-expiry-reminder";

    public JobSchedule Schedule { get; } =
        JobSchedule.ByCron(DailyCron, TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"));

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var businessDate = clock.Today();
        var reminders = await ScanAsync(businessDate, cancellationToken);
        var failures = new List<Exception>();
        foreach (var reminder in reminders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await writer.TryPublishAsync(reminder, businessDate, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                failures.Add(new InvalidOperationException($"Contract reminder {reminder} failed.", ex));
            }
        }

        if (failures.Count != 0)
            throw new AggregateException("One or more contract reminders failed.", failures);
    }

    private async Task<IReadOnlySet<ContractReminderKey>> ScanAsync(LocalDate businessDate, CancellationToken cancellationToken)
    {
        var earliestExpiry = businessDate.PlusDays(ContractReminderPolicy.Thresholds.Min());
        var latestExpiry = businessDate.PlusDays(ContractReminderPolicy.Thresholds.Max());
        var reminders = new HashSet<ContractReminderKey>();
        Guid? cursor = null;

        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await contracts.GetReminderCandidatesAsync(
                businessDate, earliestExpiry, latestExpiry, cursor, PageSize, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var candidate in page.Items)
            {
                if (ContractReminderPolicy.EligibleReminder(candidate.ContractId, candidate.EffectiveTo, businessDate) is { } reminder)
                    reminders.Add(reminder);
            }

            cursor = page.NextCursor;
        } while (cursor is not null);

        return reminders;
    }
}
