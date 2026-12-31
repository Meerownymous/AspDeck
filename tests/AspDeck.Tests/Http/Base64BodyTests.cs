using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.OpenApi;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class Base64BodyTests
{
    [Theory]
    [InlineData("R3LDvG5lciBUZWU=", HttpStatusCode.OK, "\"Grüner Tee\"")]
    [InlineData("R3LDvG5l\r\nciBUZWU=\n", HttpStatusCode.OK, "\"Grüner Tee\"")]
    [InlineData("77u/VGVh", HttpStatusCode.OK, "\"Tea\"")]
    [InlineData("", HttpStatusCode.OK, "\"\"")]
    [InlineData("R3LDvG5lciBUZWU", HttpStatusCode.BadRequest, "")]
    [InlineData("Green tea!", HttpStatusCode.BadRequest, "")]
    public async Task ReadsText(string body, HttpStatusCode status, string expected)
    {
        var answer =
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/notes")
                            .Taking(new Base64Body())
                            .Responding(note => note, new Ok200())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/notes") { Content = new StringContent(body) }
            );

        Assert.Equal(
            (status, expected),
            (answer.Status, status == HttpStatusCode.OK ? answer.Body : "")
        );
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/json")]
    [InlineData("application/x-www-form-urlencoded")]
    [InlineData("")]
    public async Task TakesEachContentType(string contentType)
    {
        var content = new ByteArrayContent("VGVh"u8.ToArray());
        content.Headers.TryAddWithoutValidation("Content-Type", contentType);

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"Tea\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/notes")
                            .Taking(new Base64Body())
                            .Responding(note => note, new Ok200())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/notes") { Content = content }
            )
        );
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("DELETE")]
    public async Task RefusesMethodWithoutBodyBeforeStart(string method)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new HttpMethodRoute(
                        method,
                        "/notes",
                        new WishNoting<string>([])
                            .Taking(new Base64Body())
                            .Responding(new Ok200(), new NotFound404())
                    )
                )
            );

        Assert.Equal(
            $"The route {method} /notes cannot be built. It takes a Base64Body, and {method} reads no body. "
            + "Take values of the path or the query, or use Post, Put or Patch.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [ClassData(typeof(TwiceTakenBodyRoutes))]
    public async Task RefusesSecondBodyBeforeStart(IRoute route)
    {
        using var app =
            new TestedApp(
                new Routes(route)
            );

        Assert.StartsWith(
            "The route POST /notes cannot be built. It takes the body twice.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("requestBody", "content", """{"*/*":{"schema":{"type":"string"}}}""")]
    [InlineData("responses", "400", """{"description":"Bad Request"}""")]
    public async Task DescribesBodyAndRefusal(string part, string name, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/notes")
                        .Taking(new Base64Body())
                        .Responding(note => note, new Created201()),
                    "paths",
                    "/notes",
                    "post",
                    part,
                    name
                ).Answer("/openapi.json")
            ).Body
        );
}
