using Microsoft.Extensions.Logging;
using PortFlow.Contract.Api;
using PortFlow.ESign.Api;
using PortFlow.Notification.Events;
using PortFlow.Notification.Infrastructure;
using PortFlow.Shared.Events;
using PortFlow.Shared.Id;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Time;
using NotificationEntity = PortFlow.Notification.Domain.Notification;

namespace PortFlow.Notification.Application;

internal sealed class ContractSigningNotificationHandler<TEvent>(IContractQuery contracts, NotificationStore store,
    ITransactionRunner tx, IBusinessClock clock, DomainEventPublisher publisher,
    ILogger<ContractSigningNotificationHandler<TEvent>> log) : IDomainEventListener<TEvent> where TEvent : IDomainEvent
{
    public Task HandleAsync(TEvent e, CancellationToken ct)
    {
        switch (e)
        {
            case SigningCompleted { DocumentType: "CONTRACT" } completed:
                return DeliverAsync(e, completed.DocumentId, "esign.SigningCompleted", "Ký hợp đồng thành công",
                    "đã được ký thành công", ct);
            case SigningFailed { DocumentType: "CONTRACT", Outcome: "FAILED" } failed:
                return DeliverAsync(e, failed.DocumentId, "esign.SigningFailed", "Ký hợp đồng không thành công",
                    "ký không thành công", ct);
            case SigningFailed { DocumentType: "CONTRACT", Outcome: null } legacy:
                log.LogWarning(
                    "Contract signing outcome requires review for legacy event {EventId}, session {SessionId}, contract {ContractId}",
                    legacy.Metadata.EventId, legacy.SessionId, legacy.DocumentId);
                return Task.CompletedTask;
            default:
                return Task.CompletedTask;
        }
    }

    private Task DeliverAsync(IDomainEvent source, Guid contractId, string type, string title, string result,
        CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var recipient = await contracts.GetNotificationRecipientAsync(contractId, token);
        if (recipient is null || recipient.OwnerId == Guid.Empty)
            throw new InvalidOperationException(
                $"Contract {contractId:D} has no signing notification recipient for event {source.Metadata.EventId:D}.");

        var now = clock.Now();
        var notification = NotificationEntity.Create(recipient.OwnerId, source.Metadata, type, title,
            $"Hợp đồng {recipient.ContractNumber} {result}.", $"/contracts/{contractId:D}", now);
        if (await store.InsertAsync(notification, token))
        {
            var metadata = source.Metadata with
            {
                EventId = UuidV7.Next(), OccurredAt = now, ActorId = Guid.Empty, ActorName = "system"
            };
            await publisher.PublishAsync(new NotificationCreated(metadata, notification.Id, recipient.OwnerId), token);
        }
    }, ct);
}
