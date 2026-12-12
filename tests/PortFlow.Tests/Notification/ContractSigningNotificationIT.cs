using System.Net;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using NSubstitute;
using PortFlow.Contract.Api;
using PortFlow.ESign.Api;
using PortFlow.Shared.Events;
using PortFlow.Shared.Outbox;
using PortFlow.Shared.Persistence;
using PortFlow.Tests.Support;
using PortFlow.Tests.Support.Security;

namespace PortFlow.Tests.Notification;

public sealed class ContractSigningNotificationIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Delivers_once_to_owner_and_preserves_read_state(bool completed)
    {
        var id = Guid.NewGuid();
        var owner = completed ? SeedUser.SALESMGR : SeedUser.SALES01;
        await SeedAsync(id, completed ? owner.Id : null);
        var source = completed ? (IDomainEvent)Completed(id) : Failed(id, "FAILED");
        var eventId = source.Metadata.EventId;

        await Task.WhenAll(PublishAsync(source), PublishAsync(source));
        await WaitForListenerAsync(eventId, "COMPLETED", 2);
        var notificationId = Assert.Single(await ListAsync<Guid>(
            "SELECT id FROM notification.notification WHERE source_event_id=@eventId", new { eventId }));
        Assert.Equal(1, await CountAsync("""
            SELECT count(*) FROM notification.notification
            WHERE id=@notificationId AND recipient_user_id=@recipient AND title=@title
              AND type=@type AND body=@body AND link=@link
            """, new
        {
            notificationId, recipient = owner.Id, link = $"/contracts/{id:D}",
            title = completed ? "Ký hợp đồng thành công" : "Ký hợp đồng không thành công",
            type = completed ? "esign.SigningCompleted" : "esign.SigningFailed",
            body = $"Hợp đồng SIG-{id} " + (completed ? "đã được ký thành công." : "ký không thành công.")
        }));

        var path = $"/api/v1/notifications/{notificationId}/read";
        using var denied = await ClientAs(SeedUser.OPS01).PutAsync(path, null);
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        using var allowed = await ClientAs(owner).PutAsync(path, null);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        var read = await ScalarAsync<string>("SELECT read_at::text FROM notification.notification WHERE id=@notificationId", new { notificationId });
        Assert.False(string.IsNullOrEmpty(read));

        await PublishAsync(source);
        await WaitForListenerAsync(eventId, "COMPLETED", 3);
        Assert.Equal(read, await ScalarAsync<string>("SELECT read_at::text FROM notification.notification WHERE id=@notificationId", new { notificationId }));
        Assert.Equal(1, await RowsAsync(eventId));
        Assert.Equal(1, await CountAsync("""
            SELECT count(*) FROM shared.event_publication
            WHERE event_type LIKE '%.NotificationCreated,%'
              AND serialized_event::jsonb->>'notificationId'=@id
            """, new { id = notificationId.ToString() }));
    }

    [Theory]
    [InlineData("CANCELLED")]
    [InlineData("EXPIRED")]
    [InlineData(null)]
    public async Task Excluded_or_legacy_result_completes_without_creating_a_notification(string? outcome)
    {
        var source = Failed(Guid.NewGuid(), outcome);
        await PublishAsync(source);
        await WaitForListenerAsync(source.Metadata.EventId, "COMPLETED");
        Assert.Equal(0, await RowsAsync(source.Metadata.EventId));
    }

    [Fact]
    public async Task Concurrent_listener_transactions_write_one_notification_and_one_created_event()
    {
        var id = Guid.NewGuid();
        await SeedAsync(id, null);
        var source = Completed(id);
        await using var left = Fixture.App.Services.CreateAsyncScope();
        await using var right = Fixture.App.Services.CreateAsyncScope();
        await Task.WhenAll(
            Handler<SigningCompleted>(left.ServiceProvider).HandleAsync(source, default),
            Handler<SigningCompleted>(right.ServiceProvider).HandleAsync(source, default));

        var eventId = source.Metadata.EventId;
        Assert.Equal(1, await RowsAsync(eventId));
        Assert.Equal(1, await CountAsync("""
            SELECT count(*) FROM shared.event_publication p
            JOIN notification.notification n ON n.id=(p.serialized_event::jsonb->>'notificationId')::uuid
            WHERE p.event_type LIKE '%.NotificationCreated,%' AND n.source_event_id=@eventId
            """, new { eventId }));
    }

    [Fact]
    public async Task Payment_sheet_events_are_ignored_by_the_contract_handlers()
    {
        var id = Guid.NewGuid();
        var completed = Completed(id) with { DocumentType = "PAYMENT_SHEET" };
        var failed = Failed(id, "FAILED") with { DocumentType = "PAYMENT_SHEET" };
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        await Handler<SigningCompleted>(scope.ServiceProvider).HandleAsync(completed, default);
        await Handler<SigningFailed>(scope.ServiceProvider).HandleAsync(failed, default);
        Assert.Equal(0, await RowsAsync(completed.Metadata.EventId));
        Assert.Equal(0, await RowsAsync(failed.Metadata.EventId));
    }

    [Fact]
    public async Task Missing_contract_keeps_outbox_incomplete_and_recovery_delivers_after_correction()
    {
        var id = Guid.NewGuid();
        var source = Completed(id);
        await PublishAsync(source);
        await WaitForListenerAsync(source.Metadata.EventId, "FAILED");
        Assert.Equal(0, await RowsAsync(source.Metadata.EventId));

        await SeedAsync(id, null);
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IncompleteEventPublications>()
            .ResubmitOlderThanAsync(TimeSpan.Zero, default);
        await WaitForListenerAsync(source.Metadata.EventId, "COMPLETED");
        Assert.Equal(1, await RowsAsync(source.Metadata.EventId));
    }

    [Fact]
    public async Task Lookup_exception_propagates_without_writing_a_notification()
    {
        var source = Completed(Guid.NewGuid());
        var lookup = Substitute.For<IContractQuery>();
        var unavailable = new TimeoutException("Test lookup timeout");
        lookup.GetNotificationRecipientAsync(source.DocumentId, Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<ContractNotificationRecipient?>(unavailable));
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var handler = (IDomainEventListener<SigningCompleted>)ActivatorUtilities.CreateInstance(
            services, Registration<SigningCompleted>(services).HandlerType, lookup);
        Assert.Same(unavailable, await Assert.ThrowsAsync<TimeoutException>(() => handler.HandleAsync(source, default)));
        Assert.Equal(0, await RowsAsync(source.Metadata.EventId));
    }

    private static EventMetadata Metadata() => new(Guid.NewGuid(), Instant.FromUtc(2026, 11, 28, 0, 0),
        Guid.NewGuid(), "test", "signing-results");

    private static SigningCompleted Completed(Guid id) =>
        new(Metadata(), Guid.NewGuid(), "CONTRACT", id, Guid.NewGuid(), new string('a', 64));

    private static SigningFailed Failed(Guid id, string? outcome) =>
        new(Metadata(), Guid.NewGuid(), "CONTRACT", id, "FAILED") { Outcome = outcome };

    private static DomainEventListenerRegistration Registration<T>(IServiceProvider services) where T : IDomainEvent =>
        Assert.Single(services.GetServices<DomainEventListenerRegistration>(), registration =>
            registration.EventType == typeof(T) && registration.HandlerType.Name.StartsWith("ContractSigningNotificationHandler"));

    private static IDomainEventListener<T> Handler<T>(IServiceProvider services) where T : IDomainEvent =>
        (IDomainEventListener<T>)services.GetRequiredService(Registration<T>(services).HandlerType);

    private async Task PublishAsync(IDomainEvent source)
    {
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await services.GetRequiredService<ITransactionRunner>().ExecuteAsync(ct =>
            services.GetRequiredService<DomainEventPublisher>().PublishAsync(source, ct));
    }

    private Task WaitForListenerAsync(Guid eventId, string status, int count = 1) =>
        Eventually.UntilAsync(async () => await CountAsync("""
            SELECT count(*) FROM shared.event_publication
            WHERE serialized_event::jsonb->'metadata'->>'eventId'=@id
              AND listener_id LIKE '%ContractSigningNotificationHandler%' AND status=@status
            """, new { id = eventId.ToString(), status }) == count, TimeSpan.FromSeconds(15));

    private Task<long> RowsAsync(Guid eventId) =>
        CountAsync("SELECT count(*) FROM notification.notification WHERE source_event_id=@eventId", new { eventId });

    private Task SeedAsync(Guid id, Guid? submitter) => ExecuteAsync("""
        INSERT INTO contract.contract(id,number,customer_id,title,effective_from,effective_to,value,
          payment_days,payment_method,status,requires_esign,signing_state,owner_department_id,submitter_id,created_by,updated_by)
        VALUES(@id,@number,@customer,'Signing notification test',DATE '2075-01-01',DATE '2075-12-31',
          1,30,'BANK_TRANSFER','APPROVED',true,'PENDING',@department,@submitter,@creator,@creator)
        """, new { id, number = $"SIG-{id}", customer = Guid.NewGuid(), department = SeedUser.DEPT_KD, submitter, creator = SeedUser.SALES01.Id });
}
