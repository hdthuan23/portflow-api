using NodaTime;
using NSubstitute;
using PortFlow.Contract.Api;
using PortFlow.Host.F11;
using PortFlow.Shared.Time;

namespace PortFlow.Tests.F11;

public class ContractReminderJobTests
{
    private static readonly LocalDate BusinessDate = new(2026, 11, 18);
    private readonly IContractQuery _contracts = Substitute.For<IContractQuery>();
    private readonly TestClock _clock = new();
    private readonly IContractReminderWriter _writer = Substitute.For<IContractReminderWriter>();

    [Fact]
    public void ScheduleUsesVietnamTimeForUtcWorker()
    {
        var schedule = new ContractReminderJob(_clock, _contracts, _writer).Schedule;
        Assert.Equal("Asia/Ho_Chi_Minh", schedule.TimeZone?.Id);
        var before = new DateTimeOffset(2026, 11, 18, 0, 59, 0, TimeSpan.Zero);
        var after = before.AddMinutes(2);

        Assert.Equal(TimeSpan.FromMinutes(1), schedule.DelayFrom(before));
        Assert.Equal(TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1), schedule.DelayFrom(after));
    }

    [Fact]
    public async Task ScanUsesOneBusinessDateAndFindsDistinctExactMilestonesAcrossPages()
    {
        var first = Enumerable.Range(0, 100).Select(_ => Candidate(29)).ToArray();
        first[0] = Candidate(30);
        var cursor = first[^1].ContractId;
        var at15 = Candidate(15);
        var at7 = Candidate(7);
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        Query(null, token).Returns(_ =>
        {
            _clock.NowValue = Instant.FromUtc(2026, 11, 18, 17, 1);
            return Task.FromResult(new ContractReminderCandidatesPage(first, cursor));
        });
        Query(cursor, token).Returns(Task.FromResult(new ContractReminderCandidatesPage(
            [at15, at7, first[0], Candidate(8), Candidate(31)], null)));

        await new ContractReminderJob(_clock, _contracts, _writer).RunAsync(token);

        await _writer.Received(1).TryPublishAsync(new(first[0].ContractId, first[0].EffectiveTo, 30), BusinessDate, token);
        await _writer.Received(1).TryPublishAsync(new(at15.ContractId, at15.EffectiveTo, 15), BusinessDate, token);
        await _writer.Received(1).TryPublishAsync(new(at7.ContractId, at7.EffectiveTo, 7), BusinessDate, token);
        Assert.Equal(3, _writer.ReceivedCalls().Count());
        Assert.Equal(1, _clock.ReadCount);
        Received.InOrder(() =>
        {
            _ = Query(null, token);
            _ = Query(cursor, token);
        });
        Assert.Equal(2, _contracts.ReceivedCalls().Count());
    }

    [Fact]
    public async Task ScanFollowsCursorOnEmptyPageAndStopsAtEmptyFinalPage()
    {
        var cursor = Guid.NewGuid();
        Query(null).Returns(Task.FromResult(new ContractReminderCandidatesPage([], cursor)));
        Query(cursor).Returns(Task.FromResult(new ContractReminderCandidatesPage([], null)));

        await new ContractReminderJob(_clock, _contracts, _writer).RunAsync(default);
        Assert.Empty(_writer.ReceivedCalls());
        Received.InOrder(() =>
        {
            _ = Query(null);
            _ = Query(cursor);
        });
        Assert.Equal(2, _contracts.ReceivedCalls().Count());
    }

    [Fact]
    public async Task RunAsyncDoesNotQueryIfAlreadyCancelled()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ContractReminderJob(_clock, _contracts, _writer).RunAsync(cancellation.Token));

        Assert.Empty(_contracts.ReceivedCalls());
    }

    [Fact]
    public async Task RunAsyncStopsPagingWhenCancelledDuringQuery()
    {
        using var cancellation = new CancellationTokenSource();
        Query(null, cancellation.Token).Returns(_ =>
        {
            cancellation.Cancel();
            return Task.FromResult(new ContractReminderCandidatesPage([], Guid.NewGuid()));
        });

        var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ContractReminderJob(_clock, _contracts, _writer).RunAsync(cancellation.Token));

        Assert.Equal(cancellation.Token, error.CancellationToken);
        Assert.Single(_contracts.ReceivedCalls());
    }

    [Fact]
    public async Task RunAsyncPropagatesQueryFailureOnLaterPage()
    {
        var cursor = Guid.NewGuid();
        var failure = new InvalidOperationException("F04 query failed");
        Query(null).Returns(Task.FromResult(new ContractReminderCandidatesPage([Candidate(30)], cursor)));
        Query(cursor).Returns(Task.FromException<ContractReminderCandidatesPage>(failure));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new ContractReminderJob(_clock, _contracts, _writer).RunAsync(default));

        Assert.Same(failure, error);
        Assert.Empty(_writer.ReceivedCalls());
        Assert.Equal(2, _contracts.ReceivedCalls().Count());
    }

    private Task<ContractReminderCandidatesPage> Query(Guid? cursor, CancellationToken token = default) =>
        _contracts.GetReminderCandidatesAsync(BusinessDate, BusinessDate.PlusDays(7), BusinessDate.PlusDays(30),
            cursor, 100, token);

    private static ContractReminderCandidate Candidate(int daysUntilExpiry) =>
        new(Guid.NewGuid(), "CTR", Guid.NewGuid(), BusinessDate.PlusDays(daysUntilExpiry), daysUntilExpiry,
            Guid.NewGuid(), Guid.NewGuid());

    private sealed class TestClock : IBusinessClock
    {
        public DateTimeZone Zone => IBusinessClock.DefaultZone;
        public Instant NowValue { get; set; } = Instant.FromUtc(2026, 11, 18, 16, 59);
        public int ReadCount { get; private set; }

        public Instant Now()
        {
            ReadCount++;
            return NowValue;
        }
    }
}
