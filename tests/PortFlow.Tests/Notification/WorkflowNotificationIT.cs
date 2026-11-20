using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using PortFlow.Notification.Application;
using PortFlow.Notification.Infrastructure;
using PortFlow.Shared.Events;
using PortFlow.Shared.Persistence;
using PortFlow.Tests.Support;
using PortFlow.Workflow.Api;
using PortFlow.Workflow.Api.Events;

namespace PortFlow.Tests.Notification;

public sealed class WorkflowNotificationIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    private static EventMetadata Metadata() => new(Guid.NewGuid(), Instant.FromUtc(2026, 11, 17, 0, 0), Guid.NewGuid(), "test", "test");
    private async Task Publish(IDomainEvent e)
    {
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ITransactionRunner>().ExecuteAsync(ct =>
            scope.ServiceProvider.GetRequiredService<DomainEventPublisher>().PublishAsync(e, ct));
    }
    private Task<long> Rows(Guid eventId) => CountAsync("SELECT count(*) FROM notification.notification WHERE source_event_id=@eventId", new { eventId });

    [Fact]
    public async Task SharedDeliveryMapsAllEventsAndRetriesPreserveReadState()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var submitter = Guid.NewGuid();
        var document = Guid.NewGuid(); var instance = Guid.NewGuid();
        IDomainEvent[] events = [
            new StepAssigned(Metadata(), instance, "TEST/TYPE", document, 1, 1, "Review", new[] { a, b, a }, null, submitter, DocumentSummary.Empty()),
            new DocumentApproved(Metadata(), instance, "TEST/TYPE", document, submitter, false, DocumentSummary.Empty()),
            new DocumentRejected(Metadata(), instance, "TEST/TYPE", document, submitter, a, "private comment", DocumentSummary.Empty()),
            new RevisionRequested(Metadata(), instance, "TEST/TYPE", document, submitter, a, 1, "private comment", DocumentSummary.Empty())];
        foreach (var e in events) await Publish(e);
        for (int i = 0; i < events.Length; i++)
        {
            var e = events[i]; var expected = i == 0 ? new[] { a, b } : new[] { submitter };
            await Eventually.UntilAsync(async () => await Rows(e.Metadata.EventId) == expected.Length, TimeSpan.FromSeconds(15));
            var recipients = await ListAsync<Guid>("SELECT recipient_user_id FROM notification.notification WHERE source_event_id=@id", new { id = e.Metadata.EventId });
            Assert.Equal(expected.Order(), recipients.Order());
            Assert.Equal(0, await CountAsync("SELECT count(*) FROM notification.notification WHERE source_event_id=@id AND (body LIKE '%private comment%' OR link <> @link)",
                new { id = e.Metadata.EventId, link = $"/review/TEST%2FTYPE/{document:D}" }));
        }
        await ExecuteAsync("UPDATE notification.notification SET read_at='2026-11-17T00:00:00Z' WHERE source_event_id=@id", new { id = events[0].Metadata.EventId });
        foreach (var e in events) await Publish(e);
        foreach (var e in events)
            await Eventually.UntilAsync(async () => await CountAsync("SELECT count(*) FROM shared.event_publication WHERE serialized_event LIKE @id AND listener_id LIKE '%NotificationHandler' AND completion_date IS NULL", new { id = "%" + e.Metadata.EventId + "%" }) == 0, TimeSpan.FromSeconds(15));
        Assert.Equal(2, await Rows(events[0].Metadata.EventId));
        Assert.Equal(2, await CountAsync("SELECT count(*) FROM notification.notification WHERE source_event_id=@id AND read_at='2026-11-17T00:00:00Z'", new { id = events[0].Metadata.EventId }));
        foreach (var e in events.Skip(1)) Assert.Equal(1, await Rows(e.Metadata.EventId));
    }

    [Fact]
    public async Task MultiRecipientFailureRollsBackAndRetryCommitsAllRecipients()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var e = new StepAssigned(Metadata(), Guid.NewGuid(), "TEST", Guid.NewGuid(), 1, 1, "Review", new[] { a, b }, null, Guid.NewGuid(), DocumentSummary.Empty());
        await using (var scope = Fixture.App.Services.CreateAsyncScope())
        {
            var handler = scope.ServiceProvider.GetRequiredService<StepAssignedNotificationHandler>();
            await Assert.ThrowsAsync<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<ITransactionRunner>().ExecuteAsync(async ct =>
            { await handler.HandleAsync(e, ct); throw new InvalidOperationException("Simulated listener transaction failure before completion"); }));
        }
        Assert.Equal(0, await Rows(e.Metadata.EventId));
        await Publish(e);
        await Eventually.UntilAsync(async () => await Rows(e.Metadata.EventId) == 2, TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task MissingRecipientFailsWithoutPartialNotifications()
    {
        var e = new StepAssigned(Metadata(), Guid.NewGuid(), "TEST", Guid.NewGuid(), 1, 1, "Review", new[] { Guid.NewGuid(), Guid.Empty }, null, Guid.NewGuid(), DocumentSummary.Empty());
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<StepAssignedNotificationHandler>().HandleAsync(e, default));
        Assert.Equal(0, await Rows(e.Metadata.EventId));
        await Assert.ThrowsAsync<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<DocumentApprovedNotificationHandler>().HandleAsync(
            new DocumentApproved(Metadata(), Guid.NewGuid(), "TEST", Guid.NewGuid(), Guid.Empty, false, DocumentSummary.Empty()), default));
    }
}
