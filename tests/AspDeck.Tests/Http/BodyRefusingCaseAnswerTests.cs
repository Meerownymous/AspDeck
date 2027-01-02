using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class BodyRefusingCaseAnswerTests
{
    [Theory]
    [InlineData("no content", HttpStatusCode.NoContent)]
    [InlineData("not found", HttpStatusCode.NotFound)]
    [InlineData("conflict", HttpStatusCode.Conflict)]
    [InlineData("unavailable", HttpStatusCode.ServiceUnavailable)]
    [InlineData("own", HttpStatusCode.Gone)]
    public async Task SendsAnswerWithoutBody(string name, HttpStatusCode status) =>
        Assert.Equal(
            new Answer(status, ""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/todos")
                            .Taking()
                            .Responding(
                                () => { },
                                new Dictionary<string, ICaseAnswer>
                                {
                                    ["no content"] = new NoContent204(),
                                    ["not found"] = new NotFound404(),
                                    ["conflict"] = new Conflict409(),
                                    ["unavailable"] = new Unavailable503(),
                                    ["own"] = new Gone()
                                }[name]
                            )
                    )
                )
            ).Answer("/todos")
        );

    [Theory]
    [InlineData("ok")]
    [InlineData("created")]
    [InlineData("unprocessable")]
    [InlineData("own status")]
    [InlineData("own text")]
    public async Task RefusesBodyBeforeStart(string name)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Delete("/todos")
                        .Taking()
                        .Responding(
                            () => { },
                            new Dictionary<string, ICaseAnswer>
                            {
                                ["ok"] = new Ok200(),
                                ["created"] = new Created201(),
                                ["unprocessable"] = new Unprocessable422(),
                                ["own status"] = new JsonCaseAnswer(202),
                                ["own text"] = new TextCaseAnswer("Done")
                            }[name]
                        )
                )
            );

        Assert.Equal(
            "The route DELETE /todos cannot be built. Its method returns nothing, and its answer has a body. "
            + "Name one without, such as NoContent204.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
