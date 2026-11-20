using PortFlow.Notification.Infrastructure;
using PortFlow.Notification.Events;
using PortFlow.Shared.Id;
using PortFlow.Shared.Events;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Time;
using PortFlow.Workflow.Api.Events;
using NotificationEntity = PortFlow.Notification.Domain.Notification;

namespace PortFlow.Notification.Application;

internal static class WorkflowNotifications
{
    internal static Task CreateAsync(NotificationStore store, ITransactionRunner tx, IBusinessClock clock,
        IDomainEvent source, IEnumerable<Guid> recipients, string type, string title, string body,
        string documentType, Guid documentId, DomainEventPublisher publisher, CancellationToken ct)
    {
        var ids = recipients.Distinct().ToArray();
        if (ids.Length == 0 || ids.Contains(Guid.Empty))
            throw new InvalidOperationException("Workflow event is missing a notification recipient; delivery must be retried after correction.");
        if (documentId == Guid.Empty || string.IsNullOrWhiteSpace(documentType) || source.Metadata.EventId == Guid.Empty)
            throw new InvalidOperationException("Workflow notification requires document and source event identity.");
        return tx.ExecuteAsync(async token =>
        {
            var createdAt = clock.Now();
            var link = $"/review/{Uri.EscapeDataString(documentType)}/{documentId:D}";
            foreach (var recipient in ids)
            {
                var notification = NotificationEntity.Create(recipient, source.Metadata, type, title, body, link, createdAt);
                if (await store.InsertAsync(notification, token))
                {
                    var metadata = source.Metadata with { EventId = UuidV7.Next(), OccurredAt = createdAt, ActorId = Guid.Empty, ActorName = "system" };
                    await publisher.PublishAsync(new NotificationCreated(metadata, notification.Id, recipient), token);
                }
            }
        }, ct);
    }
}

public sealed class StepAssignedNotificationHandler(NotificationStore store, ITransactionRunner tx, IBusinessClock clock, DomainEventPublisher publisher)
    : IDomainEventListener<StepAssigned>
{
    public Task HandleAsync(StepAssigned e, CancellationToken ct) =>
        WorkflowNotifications.CreateAsync(store, tx, clock, e, e.AssigneeIds, "workflow.StepAssigned",
            "Workflow step assigned", "A workflow step requires your review.", e.DocumentType, e.DocumentId, publisher, ct);
}

public sealed class DocumentApprovedNotificationHandler(NotificationStore store, ITransactionRunner tx, IBusinessClock clock, DomainEventPublisher publisher)
    : IDomainEventListener<DocumentApproved>
{
    public Task HandleAsync(DocumentApproved e, CancellationToken ct) =>
        WorkflowNotifications.CreateAsync(store, tx, clock, e, new[] { e.SubmitterId }, "workflow.DocumentApproved",
            "Document approved", "Your document has been approved.", e.DocumentType, e.DocumentId, publisher, ct);
}

public sealed class DocumentRejectedNotificationHandler(NotificationStore store, ITransactionRunner tx, IBusinessClock clock, DomainEventPublisher publisher)
    : IDomainEventListener<DocumentRejected>
{
    public Task HandleAsync(DocumentRejected e, CancellationToken ct) =>
        WorkflowNotifications.CreateAsync(store, tx, clock, e, new[] { e.SubmitterId }, "workflow.DocumentRejected",
            "Document rejected", "Your document has been rejected.", e.DocumentType, e.DocumentId, publisher, ct);
}

public sealed class RevisionRequestedNotificationHandler(NotificationStore store, ITransactionRunner tx, IBusinessClock clock, DomainEventPublisher publisher)
    : IDomainEventListener<RevisionRequested>
{
    public Task HandleAsync(RevisionRequested e, CancellationToken ct) =>
        WorkflowNotifications.CreateAsync(store, tx, clock, e, new[] { e.SubmitterId }, "workflow.RevisionRequested",
            "Document revision requested", "Your document requires revision.", e.DocumentType, e.DocumentId, publisher, ct);
}
