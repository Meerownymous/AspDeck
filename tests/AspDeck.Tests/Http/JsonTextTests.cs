using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Route;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class JsonTextTests
{
    [Theory]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Large"}""")]
    [InlineData("""{"tea":"Green","sugars":1,"size":"Huge"}""")]
    [InlineData("""{"tea":"Green","sugars":1,"size":1}""")]
    [InlineData("""{"tea":null,"sugars":1,"size":"Large"}""")]
    [InlineData("""{"tea":"Green"}""")]
    [InlineData("""{"tea":""")]
    [InlineData("null")]
    [InlineData("")]
    public async Task AnswersAsJsonBody(string json)
    {
        var bodyAnswer =
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/cups")
                            .Taking(new JsonBody<Cup>())
                            .Responding(cup => cup, new Ok200())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/cups")
                {
                    Content = new StringContent(json, null, "application/json")
                }
            );

        Assert.Equal(
            bodyAnswer,
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/cups")
                            .Taking(new JsonText<Cup>(new Base64Body()))
                            .Responding(cup => cup, new Ok200())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/cups")
                {
                    Content =
                        new StringContent(
                            new Base64Encoded(json)
                                .Str()
                        )
                }
            )
        );
    }

    [Fact]
    public async Task ReadsTextIfServerHasPipeForBody() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """{"title":"Tea"}"""),
            await new HostAnswers(
                new TestedApp(
                    new AsIngredient(
                        Place.BeforeRoute,
                        app =>
                            app.Use((HttpContext request, RequestDelegate next) =>
                            {
                                request.Features.Set<IRequestBodyPipeFeature>(new RequestBodyPipeFeature(request));
                                return next(request);
                            })
                    ),
                    new Routes(
                        new Post("/todos")
                            .Taking(new JsonText<NewTodo>(new Base64Body()))
                            .Responding(todo => todo, new Ok200())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/todos")
                {
                    Content = new StringContent("eyJ0aXRsZSI6IlRlYSJ9")
                }
            )
        );

    [Fact]
    public async Task RefusesWhatItsTextRefuses() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/cups")
                                .Taking(new JsonText<Cup>(new Base64Body()))
                                .Responding(cup => cup, new Ok200())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/cups") { Content = new StringContent("No Base64!") }
                )
            ).Status
        );

    [Fact]
    public async Task RefusesTooLargeBodyWithoutError() =>
        Assert.Equal(
            HttpStatusCode.RequestEntityTooLarge,
            (
                await new ServerAnswers(
                    new OnError(_ => Results.StatusCode(StatusCodes.Status503ServiceUnavailable)),
                    new AsIngredient(
                        Place.BeforeRoute,
                        app => app.Use((request, next) =>
                        {
                            request.Features.GetRequiredFeature<IHttpMaxRequestBodySizeFeature>().MaxRequestBodySize = 3;
                            return next(request);
                        })
                    ),
                    new Routes(
                        new Post("/cups")
                            .Taking(new JsonText<Cup>(new Base64Body()))
                            .Responding(cup => cup, new Ok200())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/cups") { Content = new StringContent("VGVh") }
                )
            ).Status
        );

    [Fact]
    public async Task ChecksRulesOfRecord() =>
        Assert.Contains(
            "\"errors\":{\"Count\"",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/items")
                                .Taking(new JsonText<ParcelItem>(new Base64Body()))
                                .Responding(item => item, new Ok200())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/items") { Content = new StringContent("eyJjb3VudCI6MH0=") }
                )
            ).Body
        );

    [Fact]
    public async Task ReadsTextOfQuery() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """{"title":"Tea"}"""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/todos")
                            .Taking(
                                new JsonText<NewTodo>(
                                    new ParameterRequestValue<string>(keep =>
                                        (HttpContext request, string todo) => keep(request, todo)
                                    )
                                )
                            ).Responding(todo => todo, new Ok200())
                    )
                )
            ).Answer("""/todos?todo={"title":"Tea"}""")
        );

    [Theory]
    [InlineData("requestBody", "content", """{"*/*":{"schema":{"type":"string"}}}""")]
    [InlineData("responses", "400", """{"description":"Bad Request","content":{"application/problem\u002Bjson":{"schema":{"$ref":"#/components/schemas/HttpValidationProblemDetails"}}}}""")]
    public async Task DescribesTextAndRefusal(string part, string name, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/cups")
                        .Taking(new JsonText<Cup>(new Base64Body()))
                        .Responding(cup => cup, new Created201()),
                    "paths",
                    "/cups",
                    "post",
                    part,
                    name
                ).Answer("/openapi.json")
            ).Body
        );
}
