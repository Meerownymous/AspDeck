using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class RequestValueEnvelopeTests
{
    [Theory]
    [InlineData("tea", HttpStatusCode.OK, "\"tea\"")]
    [InlineData("", HttpStatusCode.BadRequest, "")]
    public async Task HandsOverValueOfFunction(string shop, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/shop")
                            .Taking(new ShopHeaderValue())
                            .Responding(name => name, new Ok())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Get, "/shop")
                {
                    Headers = { { shop.Length > 0 ? "Shop" : "Other", shop } }
                }
            )
        );
}
