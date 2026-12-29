using System.Threading.RateLimiting;
using AspDeck.Limit;
using Xunit;

namespace AspDeck.Tests.Limit;

public sealed class FixedSpanRateLimiterTests
{
    [Fact]
    public void GivesEachNamePermitsOfItsOwn()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                2,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );

        Assert.Equal(
            [true, true, false, true],
            new[] { "ada", "ada", "ada", "bob" }
                .Select(name =>
                    limiter
                        .AttemptAcquire(name)
                        .IsAcquired
                )
        );
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public void GivesPermitsAgainAfterSpan(int waitedSeconds, bool isAcquired)
    {
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        limiter.AttemptAcquire("ada");
        time = TimeSpan.FromSeconds(waitedSeconds);

        Assert.Equal(
            isAcquired,
            limiter
                .AttemptAcquire("ada")
                .IsAcquired
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void TellsRestOfSpan(int permits)
    {
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        limiter.AttemptAcquire("ada");
        time = TimeSpan.FromSeconds(45);
        limiter
            .AttemptAcquire("ada", permits)
            .TryGetMetadata(MetadataName.RetryAfter, out var rest);

        Assert.Equal(
            TimeSpan.FromSeconds(15),
            rest
        );
    }

    [Fact]
    public void GivesReasonForFirstRefusalOfSpanAlone()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );

        Assert.Equal(
            [false, true, true, false],
            new[] { 1, 0, 1, 0 }
                .Select(permits =>
                    limiter
                        .AttemptAcquire("ada", permits)
                        .TryGetMetadata(MetadataName.ReasonPhrase, out var _)
                )
        );
    }

    [Fact]
    public void KeepsPermitsIfAskedForNone()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        limiter.AttemptAcquire("ada", 0);

        Assert.True(
            limiter
                .AttemptAcquire("ada")
                .IsAcquired
        );
    }

    [Fact]
    public async Task WaitsWhileOthersHoldLastPermit()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        var held = await limiter.AcquireAsync("ada");
        var waiting =
            limiter
                .AcquireAsync("ada")
                .AsTask();
        var isWaiting = waiting.IsCompleted is false;
        held.Dispose();

        Assert.Equal(
            (true, true),
            (isWaiting, (await waiting).IsAcquired)
        );
    }

    [Fact]
    public async Task RefusesEachWaitingOneOnceAllIsUsedUp()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        var held = await limiter.AcquireAsync("ada");
        var waiting =
            new[] { "ada", "ada", "ada" }
                .Select(name =>
                    limiter
                        .AcquireAsync(name)
                        .AsTask()
                ).ToArray();
        limiter.AttemptAcquire("ada");
        held.Dispose();

        Assert.All(
            await Task.WhenAll(waiting),
            lease => Assert.False(lease.IsAcquired)
        );
    }

    [Fact]
    public async Task PassesPermitOnIfWaitingOneCancels()
    {
        using var cancelling = new CancellationTokenSource();
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        var held = await limiter.AcquireAsync("ada");
        _ =
            limiter
                .AcquireAsync("ada", 1, cancelling.Token)
                .AsTask();
        var waiting =
            limiter
                .AcquireAsync("ada")
                .AsTask();
        await cancelling.CancelAsync();
        held.Dispose();

        Assert.True(
            (await waiting).IsAcquired
        );
    }

    [Fact]
    public async Task GivesPermitBackOnceIfLeaseIsDisposedTwice()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        var held = await limiter.AcquireAsync("ada");
        held.Dispose();
        held.Dispose();
        await limiter.AcquireAsync("ada");

        Assert.False(
            limiter
                .AcquireAsync("ada")
                .IsCompleted
        );
    }

    [Fact]
    public async Task EndsWaitForPermitOfEarlierSpan()
    {
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        var held = await limiter.AcquireAsync("ada");
        var waiting =
            limiter
                .AcquireAsync("ada")
                .AsTask();
        time = TimeSpan.FromMinutes(1);
        limiter.AttemptAcquire("ada");
        held.Dispose();

        Assert.True(
            (await waiting).IsAcquired
        );
    }

    [Fact]
    public void KeepsUsedPermitOfDisposedLease()
    {
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        limiter
            .AttemptAcquire("ada")
            .Dispose();

        Assert.False(
            limiter
                .AttemptAcquire("ada")
                .IsAcquired
        );
    }

    [Fact]
    public void ForgetsNameAfterItsSpan()
    {
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        limiter.AttemptAcquire("ada");
        time = TimeSpan.FromMinutes(1);
        limiter.AttemptAcquire("bob");

        Assert.Null(
            limiter.GetStatistics("ada")
        );
    }

    [Fact]
    public void RemembersNameDuringItsSpan()
    {
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                3,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        limiter.AttemptAcquire("ada");
        time = TimeSpan.FromSeconds(59);
        limiter.AttemptAcquire("bob");

        Assert.Equal(
            [2L],
            new[] { limiter.GetStatistics("ada") }
                .OfType<RateLimiterStatistics>()
                .Select(statistics => statistics.CurrentAvailablePermits)
        );
    }

    [Fact]
    public void KeepsNoMoreNamesThanItCanHold()
    {
        const int NAMES = 250_000;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock()
            );
        foreach (var number in Enumerable.Range(0, NAMES))
            limiter.AttemptAcquire($"{number}");

        Assert.InRange(
            Enumerable
                .Range(0, NAMES)
                .Select(number => limiter.GetStatistics($"{number}"))
                .OfType<RateLimiterStatistics>()
                .Count(),
            1,
            100_000
        );
    }

    [Fact]
    public void RemembersManyNamesThatComeAgainInNextSpan()
    {
        const int NAMES = 60_000;
        var time = TimeSpan.Zero;
        using var limiter =
            new FixedSpanRateLimiter(
                1,
                TimeSpan.FromMinutes(1),
                new GivenClock(() => time)
            );
        limiter.AttemptAcquire("ada");
        foreach (var seconds in new[] { 10, 60, 70 })
        {
            time = TimeSpan.FromSeconds(seconds);
            foreach (var number in Enumerable.Range(0, seconds == 60 ? 1 : NAMES))
                limiter.AttemptAcquire($"{number}");
            limiter.AttemptAcquire("ada");
        }

        Assert.False(
            limiter
                .AttemptAcquire("1")
                .IsAcquired
        );
    }

    [Fact]
    public async Task GivesNoPermitTooManyInRace()
    {
        const int ROUNDS = 20;
        const int RACERS = 8;
        const int LIMIT = 5;
        var acquired = new List<int>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            using var limiter =
                new FixedSpanRateLimiter(
                    LIMIT,
                    TimeSpan.FromMinutes(1),
                    new GivenClock()
                );
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var racers =
                Enumerable.Range(0, RACERS)
                    .Select(async _ =>
                        {
                            await gate.Task;
                            return limiter
                                .AttemptAcquire("ada")
                                .IsAcquired;
                        }
                    ).ToArray();
            gate.SetResult();
            await Task.WhenAll(racers);
            acquired.Add(
                racers.Count(racer => racer.Result)
            );
        }

        Assert.Equal(
            Enumerable.Repeat(LIMIT, ROUNDS),
            acquired
        );
    }
}
