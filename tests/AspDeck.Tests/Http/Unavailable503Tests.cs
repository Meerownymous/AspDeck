using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using OneOf;
using OneOf.Types;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class Unavailable503Tests
{
    [Theory]
    [InlineData("answers", HttpStatusCode.OK, "{}")]
    [InlineData("throws", HttpStatusCode.ServiceUnavailable, "")]
    [InlineData("hangs", HttpStatusCode.ServiceUnavailable, "")]
    public async Task AnswersForDatabaseThatFailsOrHangs(string state, HttpStatusCode status, string body)
    {
        Task Query(CancellationToken cancel) =>
            state switch
            {
                "answers" => Task.CompletedTask,
                "throws" => Task.FromException(new InvalidOperationException("No answer from db.shop.example")),
                _ => Task.Delay(Timeout.Infinite, CancellationToken.None)
            };

        async Task<OneOf<Success, Error>> State(CancellationToken cancel)
        {
            var query = Query(cancel);
            await Task.WhenAny(
                query,
                Task.Delay(
                    TimeSpan.FromMilliseconds(200),
                    cancel
                )
            );
            return query.IsCompletedSuccessfully ? new Success() : new Error();
        }

        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Https(),
                    new Routes(
                        new Get("/health")
                            .Taking()
                            .Responding(State, new Ok200(), new Unavailable503())
                            .Unredirected()
                            .Unlimited()
                    )
                )
            ).Answer("http://10.0.0.4/health")
        );
    }
}
