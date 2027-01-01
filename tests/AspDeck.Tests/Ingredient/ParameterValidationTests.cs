using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Http;
using AspDeck.Tests.Validation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Validation;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class ParameterValidationTests
{
    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    public async Task ValidatesBodyOfEachMethod(string method) =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new HttpMethodRoute(method, "/orders/{id}", (int id, MarkedOrder order) => order.Count + id)
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(new HttpMethod(method), "/orders/1")
                    {
                        Content = new StringContent("""{"count":0,"tea":{"name":"Green"}}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Fact]
    public async Task ValidatesRouteOfAspNetBesideRoutes() =>
        Assert.Contains(
            """
            "errors":{"Count":["The field Count must be between 1 and 99."]}
            """,
            (
                await new PostedParcelAnswers(
                    """{"count":0,"tea":{"name":"Green"}}""",
                    new Routes(
                        new Get("/", () => 1)
                    ),
                    new AsIngredient(Place.Routes, app => app.MapPost("/orders", (MarkedOrder order) => order.Count))
                ).Answer("/orders")
            ).Body
        );

    [Theory]
    [InlineData("/shelves/0?page=1", """{"shelf":["The field shelf must be between 1 and 9."]}""")]
    [InlineData("/shelves/1?page=0", """{"Page":["The field Page must be between 1 and 9."]}""")]
    [InlineData("/shelves/1?page=1", "ran")]
    public async Task ValidatesValuesOfPathAndQuery(string address, string expected) =>
        Assert.Contains(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AsIngredient(builder => builder.Services.AddSingleton(new TeaCatalog())),
                        new Routes(
                            new CompiledRoute(
                                new NewOrderCode(
                                    """
                                    public sealed record Search(
                                        [Range(1, 9)] int Page,
                                        HttpContext Context,
                                        CancellationToken Cancel,
                                        ClaimsPrincipal Caller,
                                        AspDeck.Tests.Validation.TeaCatalog Catalog,
                                        IEnumerable<AspDeck.Tests.Validation.TeaCatalog> Catalogs
                                    );
                                    """,
                                    """
                                    new Get("/shelves/{shelf}", ([Range(1, 9)] int shelf, [AsParameters] Search search) => "ran")
                                    """
                                )
                            )
                        )
                    )
                ).Answer(address)
            ).Body
        );

    [Theory]
    [InlineData("AspDeck.Tests.Validation.TeaCatalog catalog")]
    [InlineData("[FromServices] AspDeck.Tests.Validation.TeaCatalog catalog")]
    [InlineData("[FromKeyedServices(\"night\")] AspDeck.Tests.Validation.OrderedTea tea")]
    [InlineData("IEnumerable<AspDeck.Tests.Validation.TeaCatalog> catalogs")]
    [InlineData("HttpContext context, HttpRequest request, HttpResponse response")]
    [InlineData("CancellationToken cancel, ClaimsPrincipal caller")]
    [InlineData("Stream body")]
    [InlineData("System.IO.Pipelines.PipeReader body")]
    [InlineData("JsonElement body")]
    [InlineData("JsonNode body")]
    [InlineData("JsonObject body")]
    public async Task LeavesServiceAndRequestUnvalidated(string parameters) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ran"),
            await new PostedParcelAnswers(
                new AsIngredient(builder =>
                    builder.Services
                        .AddSingleton(new TeaCatalog())
                        .AddKeyedSingleton("night", new OrderedTea("G"))
                ),
                new Routes(
                    new CompiledRoute(
                        new NewOrderCode("", $"new Post(\"/\", ({parameters}) => \"ran\")")
                    )
                )
            ).Answer("/")
        );

    [Fact]
    public async Task LeavesFileUnvalidated() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/",
                                new AsHttpAnswer(
                                    (IFormFile file, IFormFileCollection files, IFormCollection form) => file.Name,
                                    endpoint => endpoint.DisableAntiforgery()
                                )
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/")
                    {
                        Content =
                            new MultipartFormDataContent
                            {
                                { new StringContent("tea"), "file", "tea.txt" }
                            }
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData(1, HttpStatusCode.OK)]
    [InlineData(33, HttpStatusCode.OK)]
    [InlineData(64, HttpStatusCode.OK)]
    [InlineData(65, HttpStatusCode.BadRequest)]
    [InlineData(5000, HttpStatusCode.BadRequest)]
    public async Task AnswersDeepBody(int depth, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new PostedParcelAnswers(
                    $"{string.Concat(Enumerable.Repeat("""{"count":1,"next":""", depth))}null{new string('}', depth)}",
                    new Routes(
                        new CompiledRoute(
                            new NewOrderCode("public sealed record NewOrder([Range(1, 9)] int Count, NewOrder? Next);")
                        )
                    )
                ).Answer("/method")
            ).Status
        );

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task KeepsValidationOfApp(bool isAheadOfRoutes)
    {
        var routes = new Routes(new Post("/", (MarkedOrder order) => order.Count));
        IIngredient[] ingredients = isAheadOfRoutes ? [new AddedValidation(), routes] : [routes, new AddedValidation()];

        Assert.Contains(
            """
            "errors":{"Count":["The field Count must be between 1 and 99."],"Tea.Name":["The field Name must be a string or array type with a minimum length of '3'."]}
            """,
            (
                await new PostedParcelAnswers("""{"count":0,"tea":{"name":"G"}}""", ingredients)
                    .Answer("/")
            ).Body
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task KeepsResolverOfApp(bool isAheadOfRoutes)
    {
        var routes = new Routes(new Post("/", (MarkedOrder order) => order.Count));
        var validation = new AddedValidation(options => options.Resolvers.Add(new LenientInfoResolver()));

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "0"),
            await new PostedParcelAnswers(
                """{"count":0,"tea":{"name":"G"}}""",
                isAheadOfRoutes ? [validation, routes] : [routes, validation]
            ).Answer("/")
        );
    }

    [Theory]
    [InlineData(3, HttpStatusCode.OK)]
    [InlineData(4, HttpStatusCode.BadRequest)]
    public async Task KeepsDepthOfApp(int depth, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new PostedParcelAnswers(
                    $"{string.Concat(Enumerable.Repeat("""{"count":1,"next":""", depth))}null{new string('}', depth)}",
                    new AddedValidation(options => options.MaxDepth = 3),
                    new Routes(
                        new CompiledRoute(
                            new NewOrderCode("public sealed record NewOrder([Range(1, 9)] int Count, NewOrder? Next);")
                        )
                    )
                ).Answer("/method")
            ).Status
        );

    [Fact]
    public async Task ValidatesSharedValueOnce()
    {
        var body =
            $$"""
            {"$id":"0","count":0,"children":[]}
            """;
        foreach (var level in Enumerable.Range(1, 28))
            body =
                $$"""
                {"$id":"{{level}}","count":1,"children":[{{body}},{"$ref":"{{level - 1}}"}]}
                """;

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new PostedParcelAnswers(
                    body,
                    new Json(
                        new GivenJsonRules(options =>
                            options.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.Preserve
                        )
                    ),
                    new Routes(
                        new CompiledRoute(
                            new NewOrderCode("public sealed class NewOrder { [Range(1, 9)] public int Count { get; set; } public List<NewOrder> Children { get; set; } }")
                        )
                    )
                ).Answer("/method")
            ).Status
        );
    }

    [Fact]
    public async Task LeavesKeyedServiceBesideAddValidation() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ran"),
            await new PostedParcelAnswers(
                new AddedValidation(),
                new AsIngredient(builder => builder.Services.AddKeyedSingleton("night", new OrderedTea("G"))),
                new Routes(
                    new Post("/", ([FromKeyedServices("night")] OrderedTea tea) => "ran")
                )
            ).Answer("/")
        );

    [Fact]
    public async Task LeavesValueThatBindsItself() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ran"),
            await new PostedParcelAnswers(
                new Routes(
                    new CompiledRoute(
                        new NewOrderCode(
                            """
                            public sealed record Page([Range(1, 9)] int Number)
                            {
                                public static ValueTask<Page> BindAsync(HttpContext context) => new(new Page(0));
                            }
                            """,
                            """new Post("/", (Page page) => "ran")"""
                        )
                    )
                )
            ).Answer("/")
        );
}
