using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Eluvion.UseCase;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class DatabaseCheckTests
{
    [Fact]
    public async Task AnswersForWorkingDatabase() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, ""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health",
                            (CancellationToken cancel) =>
                                new DatabaseCheck(new LambdaDatabase(_ => Task.CompletedTask))
                                    .Yield(new ValueTuple(), cancel)
                        ).Unredirected()
                            .Unlimited()
                    )
                )
            ).Answer("/health")
        );

    [Theory]
    [InlineData("throws")]
    [InlineData("hangs")]
    public async Task RefusesForSilentDatabase(string failure) =>
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "The database does not answer."),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health",
                            (CancellationToken cancel) =>
                                new DatabaseCheck(
                                    new LambdaDatabase(waiting =>
                                        failure == "hangs"
                                            ? Task.Delay(Timeout.Infinite, waiting)
                                            : throw new IOException("The line is dead.")
                                    )
                                ).Yield(new ValueTuple(), cancel)
                        )
                    )
                )
            ).Answer("/health")
        );
}
