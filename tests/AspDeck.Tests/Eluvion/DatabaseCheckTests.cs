using System.Net;
using AspDeck.Eluvion;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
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
                            new DatabaseCheck(new LambdaDatabase(_ => Task.CompletedTask))
                                .Taking()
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
                            new DatabaseCheck(
                                new LambdaDatabase(cancel =>
                                    failure == "hangs"
                                        ? Task.Delay(Timeout.Infinite, cancel)
                                        : throw new IOException("The line is dead.")
                                )
                            ).Taking()
                        )
                    )
                )
            ).Answer("/health")
        );
}
