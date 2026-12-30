using System.Collections.Concurrent;
using AspDeck;
using AspDeck.Tests.Clock;
using Xunit;

namespace Shop.Tests;

public sealed class RamMailBacklogTests
{
    [Fact]
    public async Task GivesLongestDueMailFirst()
    {
        var mails = new ConcurrentDictionary<Guid, WaitingMail>();
        foreach (var second in Enumerable.Range(1, 20))
        {
            var mail = new Mail(Guid.NewGuid(), "ada", $"{second}");
            mails[mail.OrderId] =
                new WaitingMail(
                    mail,
                    0,
                    DateTimeOffset.UnixEpoch.AddSeconds(second)
                );
        }

        Assert.Equal(
            Enumerable.Range(1, 20)
                .Select(second => $"{second}"),
            (
                await new RamMailBacklog(mails, TimeProvider.System)
                    .DueJobs()
            ).Select(due => due.Job.Text)
        );
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    public async Task GivesPostponedMailAfterPause(int seconds, int count)
    {
        var mails = new ConcurrentDictionary<Guid, WaitingMail>();
        await new RamMailBacklog(mails, new JumpingClock(DateTimeOffset.UnixEpoch))
            .Postpone(
                new Mail(Guid.Empty, "ada", "Thank you."),
                1,
                TimeSpan.FromSeconds(5)
            );

        Assert.Equal(
            count,
            (
                await new RamMailBacklog(
                    mails,
                    new JumpingClock(
                        DateTimeOffset.UnixEpoch.AddSeconds(seconds)
                    )
                ).DueJobs()
            ).Count
        );
    }

    [Fact]
    public async Task GivesNoEndedMail()
    {
        var mail = new Mail(Guid.Empty, "ada", "Thank you.");
        var backlog =
            new RamMailBacklog(
                new ConcurrentDictionary<Guid, WaitingMail>
                {
                    [mail.OrderId] = new(mail, 0, DateTimeOffset.UnixEpoch)
                },
                TimeProvider.System
            );
        await backlog.End(mail);

        Assert.Empty(await backlog.DueJobs());
    }

    [Fact]
    public async Task GivesNoFailedMail()
    {
        var mail = new Mail(Guid.Empty, "ada", "Thank you.");
        var backlog =
            new RamMailBacklog(
                new ConcurrentDictionary<Guid, WaitingMail>
                {
                    [mail.OrderId] = new(mail, 0, DateTimeOffset.UnixEpoch)
                },
                TimeProvider.System
            );
        await backlog.Fail(mail);

        Assert.Empty(await backlog.DueJobs());
    }
}
