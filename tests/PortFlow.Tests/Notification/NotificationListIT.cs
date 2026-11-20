using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using PortFlow.Notification.Infrastructure;
using PortFlow.Shared.Events;
using PortFlow.Tests.Support;
using PortFlow.Tests.Support.Security;
using NotificationEntity = PortFlow.Notification.Domain.Notification;

namespace PortFlow.Tests.Notification;

public sealed class NotificationListIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    private async Task<(HttpClient Client, Guid UserId, Guid[] Ids)> SeedAsync()
    {
        var userId = Guid.NewGuid();
        var client = ClientWith(TestJwtIssuer.BearerFor(userId, "notifications-" + userId.ToString("N"), "KD", "SALES"));
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<NotificationStore>();
        var now = Instant.FromUtc(2026, 11, 17, 0, 0);
        var ids = new List<Guid>();
        for (var i = 0; i < 5; i++)
        {
            // Last two share a timestamp, exercising the ID tie-breaker.
            var n = NotificationEntity.Create(userId, new(Guid.NewGuid(), now, userId, "test", "test"),
                "test", "title", "body", null, now + Duration.FromMinutes(Math.Min(i, 3)));
            Assert.True(await store.InsertAsync(n)); ids.Add(n.Id);
            if (i == 1) await store.MarkReadAsync(userId, n.Id, now);
        }
        var foreign = NotificationEntity.Create(Guid.NewGuid(), new(Guid.NewGuid(), now, userId, "test", "test"),
            "test", "foreign", "body", null, now + Duration.FromDays(1));
        Assert.True(await store.InsertAsync(foreign));
        return (client, userId, ids.ToArray());
    }

    private static Guid[] Ids(JsonElement response) => response.GetProperty("items").EnumerateArray()
        .Select(x => x.GetProperty("id").GetGuid()).ToArray();

    [Fact]
    public async Task PagesAreZeroBasedNewestFirstAndDeterministic()
    {
        var (client, _, ids) = await SeedAsync();
        var expected = ids.Reverse().ToArray();
        for (var page = 0; page < 3; page++)
        {
            var response = await client.GetAsync($"/api/v1/notifications?page={page}&size=2");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var json = await ReadJsonAsync(response);
            Assert.Equal(5, json.GetProperty("total").GetInt64());
            Assert.Equal(page, json.GetProperty("page").GetInt32());
            Assert.Equal(2, json.GetProperty("size").GetInt32());
            Assert.Equal(expected.Skip(page * 2).Take(2), Ids(json));
        }
        var empty = await ReadJsonAsync(await client.GetAsync("/api/v1/notifications?page=2147483647&size=100"));
        Assert.Empty(Ids(empty)); Assert.Equal(5, empty.GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task UnreadFilterAppliesToItemsAndTotalWithoutChangingReadState()
    {
        var (client, userId, ids) = await SeedAsync();
        var json = await ReadJsonAsync(await client.GetAsync("/api/v1/notifications?unreadOnly=true&size=100"));
        Assert.Equal(4, json.GetProperty("total").GetInt64());
        Assert.Equal(ids.Reverse().Where(id => id != ids[1]), Ids(json));
        Assert.All(json.GetProperty("items").EnumerateArray(), n => Assert.Equal(JsonValueKind.Null, n.GetProperty("readAt").ValueKind));
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<NotificationStore>();
        Assert.NotNull((await store.FindAsync(userId, ids[1]))!.ReadAt);
        Assert.Null((await store.FindAsync(userId, ids[0]))!.ReadAt);
    }

    [Fact]
    public async Task JwtIdentityCannotBeOverriddenAndAnonymousIsRejected()
    {
        var (client, _, ids) = await SeedAsync();
        var json = await ReadJsonAsync(await client.GetAsync($"/api/v1/notifications?recipientUserId={SeedUser.ADMIN.Id}&size=100"));
        Assert.Equal(ids.Reverse(), Ids(json));
        Assert.Equal(5, json.GetProperty("total").GetInt64());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Anonymous.GetAsync("/api/v1/notifications")).StatusCode);
    }

    [Fact]
    public async Task PagingBoundsFollowInboxConventionAndMalformedParametersAreRejected()
    {
        var (client, _, _) = await SeedAsync();
        var json = await ReadJsonAsync(await client.GetAsync("/api/v1/notifications?page=-1&size=0"));
        Assert.Equal(0, json.GetProperty("page").GetInt32());
        Assert.Equal(1, json.GetProperty("size").GetInt32());
        json = await ReadJsonAsync(await client.GetAsync("/api/v1/notifications?size=1000"));
        Assert.Equal(100, json.GetProperty("size").GetInt32());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.GetAsync("/api/v1/notifications?unreadOnly=invalid")).StatusCode);
    }
}
