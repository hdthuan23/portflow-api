using Dapper;
using NodaTime;
using PortFlow.Contract.Api;
using PortFlow.Contract.Api.Events;
using PortFlow.Shared.Events;
using PortFlow.Shared.Outbox;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Security;

namespace PortFlow.Host.F11;

internal sealed class ReminderScanEndedException() : InvalidOperationException("Contract reminder scan ended before commit.");

public interface IContractReminderWriter
{
    Task<bool> TryPublishAsync(ContractReminderKey scanned, LocalDate businessDate, CancellationToken ct = default, Func<bool>? isScanCurrent = null);
}

public sealed class ContractReminderWriter(
    IContractQuery contracts,
    ITransactionRunner transactions,
    DbSession session,
    DomainEventPublisher events,
    EventMetadataFactory metadata,
    IEnumerable<DomainEventListenerRegistration> listeners) : IContractReminderWriter
{
    public Task<bool> TryPublishAsync(ContractReminderKey scanned, LocalDate businessDate, CancellationToken ct = default, Func<bool>? isScanCurrent = null) =>
        transactions.ExecuteAsync(async token =>
        {
            var candidate = await contracts.RevalidateReminderCandidateForUpdateAsync(scanned.ContractId, businessDate, token);
            if (isScanCurrent?.Invoke() == false)
                throw new ReminderScanEndedException();

            if (candidate is null ||
                ContractReminderPolicy.SelectReminder(candidate.ContractId, candidate.EffectiveTo, businessDate) != scanned)
                return false;

            // Shared creates outbox rows only for registered targets. Never claim a reminder without one.
            if (!listeners.Any(listener => listener.EventType.IsAssignableFrom(typeof(ContractExpiringSoon))))
                throw new InvalidOperationException("ContractExpiringSoon requires a registered domain event listener.");

            var eventMetadata = metadata.Create(SystemUser.Instance);
            var connection = await session.OpenAsync(token);
            var inserted = await connection.ExecuteAsync(new CommandDefinition("""
                INSERT INTO scheduler.contract_reminder (contract_id, effective_to, reminder_threshold, event_id)
                SELECT @ContractId, @EffectiveTo, @ReminderThreshold, @EventId
                WHERE NOT EXISTS (
                    SELECT 1 FROM scheduler.contract_reminder
                    WHERE contract_id = @ContractId AND effective_to = @EffectiveTo
                      AND reminder_threshold <= @ReminderThreshold
                )
                ON CONFLICT (contract_id, effective_to, reminder_threshold) DO NOTHING
                """, new
            {
                scanned.ContractId,
                scanned.EffectiveTo,
                ReminderThreshold = (short)scanned.ReminderThreshold,
                eventMetadata.EventId
            }, session.Transaction, cancellationToken: token));
            if (inserted == 0)
                return false;

            await events.PublishAsync(new ContractExpiringSoon(eventMetadata, candidate.ContractId, candidate.Number,
                candidate.EffectiveTo, scanned.ReminderThreshold, candidate.OwnerId, candidate.DaysLeft), token);
            if (isScanCurrent?.Invoke() == false)
                throw new ReminderScanEndedException();
            return true;
        }, ct);
}
