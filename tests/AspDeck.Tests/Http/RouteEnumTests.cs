using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Route;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class RouteEnumTests
{
    [Theory]
    [InlineData("method")]
    [InlineData("use-case")]
    public async Task ReadsName(string kind) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"ExtraLarge\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new EchoRoutes(),
                        new UseCaseEchoRoutes()
                    )
                )
            ).Answer($"/{kind}/size/ExtraLarge")
        );

    [Theory]
    [InlineData("method", "Huge")]
    [InlineData("method", "extraLarge")]
    [InlineData("method", "1")]
    [InlineData("method", "99")]
    [InlineData("method", "-1")]
    [InlineData("method", "Small,Large")]
    [InlineData("method", "%20Small")]
    [InlineData("use-case", "Huge")]
    [InlineData("use-case", "1")]
    [InlineData("use-case", "99")]
    public async Task RefusesOtherTextAsFunctionRefusesUnknownName(string kind, string text)
    {
        var routes =
            new Routes(
                new EchoRoutes(),
                new UseCaseEchoRoutes()
            );
        var expected =
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer("/function/size/Huge");

        Assert.Equal(
            expected,
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer($"/{kind}/size/{text}")
        );
    }

    [Fact]
    public async Task ThrowsAtOtherTextIfAppWantsIt() =>
        Assert.Equal(
            new Answer(
                HttpStatusCode.InternalServerError,
                "Failed to bind parameter \"CupSize value\" from \"'99'\"."
            ),
            await new HostAnswers(
                new TestedApp(
                    new AsIngredient(app =>
                        app.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true)
                    ),
                    new OnError(exception => Results.Text(exception.Message, statusCode: 500)),
                    new Routes(new EchoRoutes())
                )
            ).Answer("/method/size/99")
        );

    [Fact]
    public async Task ReadsPlaceholderOfGroupBesideBody() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"Water plants: Large\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new RouteGroup("/cups/{size}",
                            new Post("/todos")
                                .Taking(new RouteEnum<CupSize>("size"), new JsonBody<NewTodo>())
                                .Responding((size, todo) => $"{todo.Title}: {size}", new Ok200())
                        )
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/cups/Large/todos")
                {
                    Content = new StringContent("""{"title":"Water plants"}""", null, "application/json")
                }
            )
        );

    [Fact]
    public async Task HandsPlaceholderOfGroupToUseCase() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"Large\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new RouteGroup("/cups/{size}",
                            new Get("/todos",
                                new WishNoting<CupSize>([])
                                    .Taking(new RouteEnum<CupSize>("size"))
                                    .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                            )
                        )
                    )
                )
            ).Answer("/cups/Large/todos")
        );

    [Theory]
    [InlineData("Read", HttpStatusCode.OK)]
    [InlineData("Read,Write", HttpStatusCode.BadRequest)]
    public async Task ReadsOneNameOfFlags(string text, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/files/{access}")
                                .Taking(new RouteEnum<FileAccess>("access"))
                                .Responding(access => access, new Ok200())
                        )
                    )
                ).Answer($"/files/{text}")
            ).Status
        );

    [Theory]
    [InlineData("OnTheWay", HttpStatusCode.OK)]
    [InlineData("on-the-way", HttpStatusCode.BadRequest)]
    public async Task ReadsNameOfCodeIfJsonHasAnother(string text, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/parcels/{state}")
                                .Taking(new RouteEnum<ParcelState>("state"))
                                .Responding(state => state, new Ok200())
                        )
                    )
                ).Answer($"/parcels/{text}")
            ).Status
        );

    [Fact]
    public async Task DescribesNameOfPath() =>
        Assert.Equal(
            """[{"name":"state","in":"path","required":true,"schema":{"enum":["OnTheWay"],"type":"string"}}]""",
            (
                await new DescriptionAnswers(
                    new Get("/parcels/{state}")
                        .Taking(new RouteEnum<ParcelState>("state"))
                        .Responding(state => $"{state}", new Ok200()),
                    "paths",
                    "/parcels/{state}",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("paths", "/cups/{size}", "get", "parameters")]
    [InlineData("components", "schemas", "CupSize")]
    public async Task DescribesNamesAsFunctionDoes(params string[] names)
    {
        var expected =
            await new DescriptionAnswers(
                new Get("/cups/{size}", (CupSize size) => $"{size}"),
                names
            ).Answer("/openapi.json");

        Assert.Equal(
            expected,
            await new DescriptionAnswers(
                new Get("/cups/{size}")
                    .Taking(new RouteEnum<CupSize>("size"))
                    .Responding(size => $"{size}", new Ok200()),
                names
            ).Answer("/openapi.json")
        );
    }

    [Fact]
    public async Task DescribesEachName() =>
        Assert.Equal(
            """{"enum":["Small","Large","ExtraLarge"]}""",
            (
                await new DescriptionAnswers(
                    new Get("/cups/{size}")
                        .Taking(new RouteEnum<CupSize>("size"))
                        .Responding(size => $"{size}", new Ok200()),
                    "components",
                    "schemas",
                    "CupSize"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task RefusesPathWithoutPlaceholderBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/cups/{cup}")
                        .Taking(new RouteEnum<CupSize>("size"))
                        .Responding(size => size, new Ok200())
                )
            );

        Assert.Equal(
            "The route GET /cups/{cup} cannot be built. Its path has no placeholder {size}.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("new RouteEnum<DayOfWeek>(\"day\")", "DayOfWeek day")]
    [InlineData("new RouteEnum<Guid>(\"day\")", "Guid day", "CS0315")]
    [InlineData("new RouteValue<DayOfWeek>(\"day\")", "DayOfWeek day", "CS0315")]
    public void TakesOnlyEnum(string value, string parameter, params string[] errors) =>
        Assert.Equal(
            errors,
            new CompilerErrors(
                new MethodRouteCode(value, $"void Work({parameter})", "new NoContent204()")
            )
        );
}
