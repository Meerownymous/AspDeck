using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class CaseAnswerEnvelopeTests
{
    [Theory]
    [InlineData("ok", HttpStatusCode.OK, """{"title":"Buy tea"}""")]
    [InlineData("created", HttpStatusCode.Created, """{"title":"Buy tea"}""")]
    [InlineData("unprocessable", HttpStatusCode.UnprocessableEntity, """{"title":"Buy tea"}""")]
    [InlineData("no content", HttpStatusCode.NoContent, "")]
    [InlineData("not found", HttpStatusCode.NotFound, "")]
    [InlineData("conflict", HttpStatusCode.Conflict, "")]
    [InlineData("unavailable", HttpStatusCode.ServiceUnavailable, "")]
    [InlineData("own", (HttpStatusCode)410, "")]
    public async Task SendsItsStatusAndBody(string name, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/todos")
                            .Taking()
                            .Responding(
                                () => new NewTodo("Buy tea"),
                                new Dictionary<string, ICaseAnswer>
                                {
                                    ["ok"] = new Ok200(),
                                    ["created"] = new Created201(),
                                    ["unprocessable"] = new Unprocessable422(),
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
}
