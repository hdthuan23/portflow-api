using Microsoft.Extensions.DependencyInjection;
using NodaTime;
using Npgsql;
using PortFlow.Pricing.Api;
using PortFlow.Shared.Time;
using PortFlow.Tests.Support;
using PortFlow.Tests.Support.Security;

namespace PortFlow.Tests.Pricing;

public sealed class PricingLifecycleIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task NFR01_DatabaseConstraints_RejectInvalidScopeRangeOverlapAndNoticeThreshold()
    {
        var ownerId = SeedUser.ADMIN.Id;
        var customerId = Guid.NewGuid();
        var today = await TodayAsync();

        var invalidScope = await Assert.ThrowsAsync<PostgresException>(() => InsertPriceListAsync(
            Guid.NewGuid(), "CONTRACT", null, "HANDLING", "DRAFT", today, today.PlusDays(30), ownerId));
        Assert.Equal("23514", invalidScope.SqlState);

        var invalidRange = await Assert.ThrowsAsync<PostgresException>(() => InsertPriceListAsync(
            Guid.NewGuid(), "CUSTOMER", customerId, "HANDLING", "DRAFT", today.PlusDays(10), today, ownerId));
        Assert.Equal("23514", invalidRange.SqlState);

        var firstId = Guid.NewGuid();
        await InsertPriceListAsync(
            firstId, "CUSTOMER", customerId, "HANDLING", "EFFECTIVE", today, today.PlusDays(30), ownerId);

        var overlap = await Assert.ThrowsAsync<PostgresException>(() => InsertPriceListAsync(
            Guid.NewGuid(), "CUSTOMER", customerId, "HANDLING", "EFFECTIVE", today.PlusDays(5), today.PlusDays(20), ownerId, listVersion: 2));
        Assert.Equal("23P01", overlap.SqlState);

        var invalidThreshold = await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync("""
            INSERT INTO pricing.expiry_notice (price_list_id, valid_to, days_before, event_id)
            VALUES (@id, @validTo, 10, @eventId)
            """, new { id = firstId, validTo = today.PlusDays(30).ToDateOnly(), eventId = Guid.NewGuid() }));
        Assert.Equal("23514", invalidThreshold.SqlState);
    }

    [Fact]
    public async Task NFR02_ConcurrentPublishExpiringSoon_EmitsSingleNoticeAndEvent()
    {
        var today = await TodayAsync();
        var id = Guid.NewGuid();
        await InsertPriceListAsync(
            id, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-10), today.PlusDays(15), SeedUser.ADMIN.Id);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            await using var scope = Fixture.App.Services.CreateAsyncScope();
            var api = scope.ServiceProvider.GetRequiredService<IPriceListLifecycleApi>();
            return await api.PublishExpiringSoonAsync(id);
        }));

        Assert.Equal(1, results.Count(r => r));
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM pricing.expiry_notice WHERE price_list_id = @id", new { id }));
        Assert.Equal(1, await CountAsync(
            "SELECT count(DISTINCT serialized_event) FROM shared.event_publication WHERE serialized_event LIKE @id",
            new { id = $"%{id}%" }));
    }

    [Fact]
    public async Task NFR06_GetExpiringPriceLists_PaginatesDeterministicallyWithCursor()
    {
        var today = await TodayAsync();
        var ownerId = SeedUser.ADMIN.Id;

        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();
        var draftId = Guid.NewGuid();
        var farId = Guid.NewGuid();

        await InsertPriceListAsync(id1, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-5), today.PlusDays(5), ownerId);
        await InsertPriceListAsync(id2, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-5), today.PlusDays(10), ownerId);
        await InsertPriceListAsync(id3, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-5), today.PlusDays(20), ownerId);
        await InsertPriceListAsync(draftId, "CUSTOMER", Guid.NewGuid(), "HANDLING", "DRAFT", today.PlusDays(-5), today.PlusDays(10), ownerId);
        await InsertPriceListAsync(farId, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-5), today.PlusDays(40), ownerId);

        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var readApi = scope.ServiceProvider.GetRequiredService<IPriceListReadApi>();

        var collected = new List<ExpiringPriceListItem>();
        ExpiringPriceListCursor? cursor = null;
        var pageCount = 0;
        do
        {
            var page = await readApi.GetExpiringPriceListsAsync(today, today.PlusDays(30), cursor, limit: 2);
            collected.AddRange(page.Items.Where(x => x.Id == id1 || x.Id == id2 || x.Id == id3 || x.Id == draftId || x.Id == farId));
            cursor = page.NextCursor;
            pageCount++;
            if (!page.HasMore)
                break;
        }
        while (pageCount < 20);

        Assert.Equal([id1, id2, id3], collected.Select(x => x.Id).ToArray());
        Assert.All(collected, x => Assert.Equal(ownerId, x.OwnerId));
    }

    [Fact]
    public async Task NFR10_ExpiryDateUpdateStartsNewCycle_AndCatchUpSkipsLargerThreshold()
    {
        var today = await TodayAsync();
        var id = Guid.NewGuid();
        await InsertPriceListAsync(
            id, "CUSTOMER", Guid.NewGuid(), "HANDLING", "EFFECTIVE", today.PlusDays(-10), today.PlusDays(28), SeedUser.ADMIN.Id);

        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var api = scope.ServiceProvider.GetRequiredService<IPriceListLifecycleApi>();

        Assert.True(await api.PublishExpiringSoonAsync(id));
        Assert.False(await api.PublishExpiringSoonAsync(id));
        Assert.Equal(30, await ScalarAsync<int>("SELECT days_before FROM pricing.expiry_notice WHERE price_list_id = @id", new { id }));

        await ExecuteAsync(
            "UPDATE pricing.price_list SET valid_to = @newValidTo WHERE id = @id",
            new { id, newValidTo = today.PlusDays(12).ToDateOnly() });

        Assert.True(await api.PublishExpiringSoonAsync(id));
        var thresholds = await ListAsync<int>(
            "SELECT days_before FROM pricing.expiry_notice WHERE price_list_id = @id ORDER BY days_before",
            new { id });
        Assert.Equal([15, 30], thresholds);
    }

    private async Task<LocalDate> TodayAsync()
    {
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        return scope.ServiceProvider.GetRequiredService<IBusinessClock>().Today();
    }

    private Task InsertPriceListAsync(
        Guid id,
        string scope,
        Guid? scopeId,
        string serviceType,
        string status,
        LocalDate validFrom,
        LocalDate? validTo,
        Guid ownerId,
        int listVersion = 1) =>
        ExecuteAsync("""
            INSERT INTO pricing.price_list (
                id, code, scope, scope_id, service_type, name, list_version,
                status, valid_from, valid_to, created_by
            )
            VALUES (
                @id, @code, @scope, @scopeId, @serviceType, @name, @listVersion,
                @status, @validFrom, @validTo, @ownerId
            )
            """, new
        {
            id,
            code = $"BG-IT-{id.ToString("N")[..8].ToUpperInvariant()}",
            scope,
            scopeId,
            serviceType,
            name = "IT Price List",
            listVersion,
            status,
            validFrom = validFrom.ToDateOnly(),
            validTo = validTo?.ToDateOnly(),
            ownerId,
        });
}
