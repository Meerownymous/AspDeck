using System.Collections.Concurrent;
using System.IO.Pipelines;
using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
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
    [InlineData("//4=", HttpStatusCode.BadRequest, "")]
    [InlineData("VGVhww==", HttpStatusCode.BadRequest, "")]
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

    [Fact]
    public async Task RefusesTooLargeBodyWithoutError()
    {
        var errors = new ConcurrentQueue<Exception>();
        Assert.Equal(
            (HttpStatusCode.RequestEntityTooLarge, 0),
            (
                (
                    await new ServerAnswers(
                        new OnError(exception =>
                        {
                            errors.Enqueue(exception);
                            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
                        }),
                        new AsIngredient(
                            Place.BeforeRoute,
                            app => app.Use((request, next) =>
                            {
                                request.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = 3;
                                return next(request);
                            })
                        ),
                        new Routes(
                            new Post("/notes")
                                .Taking(new Base64Body())
                                .Responding(note => note, new Ok200())
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/notes") { Content = new StringContent("VGVh") }
                    )
                ).Status,
                errors.Count
            )
        );
    }

    [Fact]
    public async Task RefusesHalfBodyWithoutError()
    {
        var messages = new ConcurrentQueue<string>();
        Assert.Equal(
            (HttpStatusCode.BadRequest, 0),
            (
                (
                    await new HostAnswers(
                        new AbortableApp(
                            CancellationToken.None,
                            messages,
                            new AsIngredient(
                                Place.BeforeRoute,
                                app => app.Use((request, next) =>
                                {
                                    var body = new Pipe();
                                    body.Writer.Complete(new BadHttpRequestException("The body ended too early."));
                                    request.Request.Body = body.Reader.AsStream();
                                    return next(request);
                                })
                            ),
                            new Routes(
                                new Post("/notes")
                                    .Taking(new Base64Body())
                                    .Responding(note => note, new Ok200())
                            )
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/notes") { Content = new StringContent("VGVh") }
                    )
                ).Status,
                messages.Count(message => message.StartsWith("Error"))
            )
        );
    }

    [Fact]
    public async Task StopsReadingIfClientLeaves()
    {
        var notes = new List<string>();
        await new HostAnswers(
            new AbortableApp(
                new CancellationToken(true),
                new Routes(
                    new Post(
                        "/notes",
                        new WishNoting<string>(notes)
                            .Taking(new Base64Body())
                            .Responding(new Ok200(), new NotFound404())
                    )
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/notes") { Content = new StringContent("VGVh") }
        );

        Assert.Empty(notes);
    }
}
