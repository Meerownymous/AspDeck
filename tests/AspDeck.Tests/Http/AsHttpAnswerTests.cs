using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class AsHttpAnswerTests
{
    [Fact]
    public async Task ConfiguresEndpoint() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Accepted, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/tea",
                            new AsHttpAnswer(
                                () => "Green tea",
                                endpoint =>
                                    endpoint.AddEndpointFilter((context, next) =>
                                    {
                                        context.HttpContext.Response.StatusCode = 202;
                                        return next(context);
                                    })
                            )
                        )
                    )
                )
            ).Answer("/tea")
        );
}
