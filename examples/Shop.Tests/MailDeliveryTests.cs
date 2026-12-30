using System.Collections.Concurrent;
using AspDeck;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using Xunit;

namespace Shop.Tests;

public sealed class MailDeliveryTests
{
    [Fact]
    public async Task SendsMailForOrder()
    {
        var sent = new TaskCompletionSource<string>();
        var mailsByOrder = new ConcurrentDictionary<Guid, WaitingMail>();
        new RamOrders(
            new RamShelf(
                new ShelfSize(5),
                new Product(1, "Green tea", 4.50m, 5)
            ),
            mailsByOrder,
            TimeProvider.System
        ).Add(
            new User(Guid.Empty, "ada", ""),
            new NewOrder(1, 2)
        );
        using var app =
            new TestedApp(
                new MailDelivery(
                    new RamMailBacklog(mailsByOrder, TimeProvider.System),
                    (mail, _) =>
                    {
                        sent.TrySetResult($"{mail.To}: {mail.Text}");
                        return Task.CompletedTask;
                    },
                    TimeProvider.System
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "ada: Thank you for 2 x Green tea.",
            await sent.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task SendsMailAgainAfterFailure()
    {
        var tries = new ConcurrentQueue<Mail>();
        var sent = new TaskCompletionSource<Mail>();
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var mail = new Mail(Guid.NewGuid(), "ada", "Thank you.");
        using var app =
            new TestedApp(
                new MailDelivery(
                    new RamMailBacklog(
                        new ConcurrentDictionary<Guid, WaitingMail>
                        {
                            [mail.OrderId] = new(mail, 0, DateTimeOffset.UnixEpoch)
                        },
                        clock
                    ),
                    (tried, _) =>
                    {
                        tries.Enqueue(tried);
                        if (tries.Count == 1)
                            throw new TimeoutException("The mail server is down.");
                        sent.TrySetResult(tried);
                        return Task.CompletedTask;
                    },
                    clock
                )
            );
        await app.StartAsync();

        Assert.Equal(
            mail,
            await sent.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Theory]
    [InlineData(2, "3 failed")]
    [InlineData(3, "failed")]
    public async Task GivesUpAfterFourTries(int failedTries, string outcome)
    {
        var noted = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new MailDelivery(
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(
                            new Mail(Guid.Empty, "ada", "Thank you."),
                            failedTries
                        ),
                        noted
                    ),
                    (_, _) => throw new TimeoutException("The mail server is down."),
                    TimeProvider.System
                )
            );
        await app.StartAsync();

        Assert.StartsWith(
            outcome,
            await noted.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }
}
