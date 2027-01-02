using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using AspDeck.Eluvion;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using Eluvion.UseCase;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class FailureLogTests
{
    [Fact]
    public async Task WritesKindOfFailureAsError()
    {
        var messages = new ConcurrentQueue<string>();
        var log = new FailureLog("memory health");
        await new HostAnswers(
            new TestedApp(
                new Log(new ProviderTarget(() => new GivenLoggerProvider(new MessageNotingLogger(messages)))),
                log,
                new Routes(
                    new Get("/health",
                        (CancellationToken cancel) =>
                            new LoggedDatabaseCheck(
                                new LambdaDatabase(_ => throw new DatabaseRefusal("", "28P01", new IOException())),
                                log
                            ).Yield(new ValueTuple(), cancel)
                    )
                )
            )
        ).Answer("/health");

        Assert.Equal(
            ["Error: The memory health failed: DatabaseRefusal 28P01, IOException "],
            messages.Where(message => message.Contains("memory health"))
        );
    }

    [Fact]
    public async Task LeavesRefusalToUseCase()
    {
        var log = new FailureLog("memory health");

        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "The database does not answer."),
            await new HostAnswers(
                new TestedApp(
                    log,
                    new Routes(
                        new Get("/health",
                            (CancellationToken cancel) =>
                                new LoggedDatabaseCheck(
                                    new LambdaDatabase(_ => throw new IOException()),
                                    log
                                ).Yield(new ValueTuple(), cancel)
                        )
                    )
                )
            ).Answer("/health")
        );
    }

    [Theory]
    [InlineData("10.1.2.3")]
    [InlineData("db.shop.example")]
    [InlineData("ada")]
    [InlineData("green tea")]
    public async Task KeepsMessagesOut(string secret)
    {
        var notes = new ConcurrentQueue<string>();
        var log = new FailureLog("memory health");
        using var app = new NotingApp(notes, log);
        await app.StartAsync();
        await log.Act(
            new AggregateException(
                "Host=db.shop.example;Username=ada;Password=green tea",
                new DatabaseRefusal(
                    "password authentication failed for user \"ada\"",
                    "28P01",
                    new IOException("10.1.2.3 closed the line", new SocketException(111, "10.1.2.3"))
                ),
                new TimeoutException("db.shop.example is silent for ada with green tea")
            )
        );

        Assert.DoesNotContain(
            notes,
            note => note.Contains(secret, StringComparison.OrdinalIgnoreCase)
        );
    }

    [Fact]
    public async Task NamesEachKindInside()
    {
        var notes = new ConcurrentQueue<string>();
        var log = new FailureLog("memory health");
        using var app = new NotingApp(notes, log);
        await app.StartAsync();
        await log.Act(
            new AggregateException(
                new DatabaseRefusal("", "28P01", new IOException("", new SocketException())),
                new TimeoutException(),
                new TimeoutException()
            )
        );

        Assert.Contains(
            notes,
            note => note.Contains(
                "failed: AggregateException, DatabaseRefusal 28P01, IOException, SocketException, TimeoutException |"
            )
        );
    }

    [Fact]
    public async Task WritesWithRedactedLog()
    {
        var notes = new ConcurrentQueue<string>();
        var log = new FailureLog("memory health");
        using var app = new NotingApp(notes, new RedactedLog(), log);
        await app.StartAsync();
        await log.Act(new IOException("10.1.2.3"));

        Assert.Contains(
            notes,
            note => note.Contains("The memory health failed: IOException |")
        );
    }

    [Fact]
    public async Task WritesIntoLogOfItsApp()
    {
        var notes = new ConcurrentQueue<string>();
        var otherNotes = new ConcurrentQueue<string>();
        var log = new FailureLog("memory health");
        using var app = new NotingApp(notes, log);
        using var otherApp = new NotingApp(otherNotes, new FailureLog("memory health"));
        await app.StartAsync();
        await otherApp.StartAsync();
        await log.Act(new IOException());

        Assert.Equal(
            (1, 0),
            (
                notes.Count(note => note.Contains("failed: IOException")),
                otherNotes.Count(note => note.Contains("failed: IOException"))
            )
        );
    }

    [Fact]
    public async Task ThrowsKindsWithoutApp() =>
        Assert.Equal(
            "The memory health failed: IOException. No app has its FailureLog yet, so the log doesn't show it. "
            + "Add the FailureLog to the ingredients of the app.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new FailureLog("memory health")
                        .Act(new IOException("10.1.2.3"))
                )
            ).ToString()
                .Split(": ", 2)[1]
                .Split(Environment.NewLine)[0]
        );

    [Fact]
    public async Task AnswersWithErrorIfAppMissesIt() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/health",
                                (CancellationToken cancel) =>
                                    new LoggedDatabaseCheck(
                                        new LambdaDatabase(_ => throw new IOException()),
                                        new FailureLog("memory health")
                                    ).Yield(new ValueTuple(), cancel)
                            )
                        )
                    )
                ).Answer("/health")
            ).Status
        );

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RefusesEmptyName(string name)
    {
        using var app = new TestedApp(new FailureLog(name));

        Assert.StartsWith(
            "A FailureLog has no name.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesSecondApp()
    {
        var log = new FailureLog("memory health");
        using var app = new TestedApp(log);
        using var otherApp = new TestedApp(log);
        await app.StartAsync();

        Assert.StartsWith(
            "The FailureLog of the memory health is already in an app.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => otherApp.StartAsync())).Message
        );
    }

    [Fact]
    public async Task LeavesRefusalToUseCaseIfLogFails()
    {
        var log = new FailureLog("memory health");

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Log(new ProviderTarget(() => new GivenLoggerProvider(new ErrorRefusingLogger()))),
                        log,
                        new Routes(
                            new Get("/health",
                                (CancellationToken cancel) =>
                                    new LoggedDatabaseCheck(
                                        new LambdaDatabase(_ => throw new IOException()),
                                        log
                                    ).Yield(new ValueTuple(), cancel)
                            )
                        )
                    )
                ).Answer("/health")
            ).Status
        );
    }
}
