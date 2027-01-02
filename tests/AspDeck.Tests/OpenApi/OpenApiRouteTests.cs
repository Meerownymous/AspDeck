using System.Collections.Concurrent;
using System.Net;
using System.Text.Json.Serialization;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenApi;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Microsoft.OpenApi;
using Xunit;

namespace AspDeck.Tests.OpenApi;

public sealed class OpenApiRouteTests
{
    [Fact]
    public async Task IsValidOpenApi()
    {
        var parsed =
            OpenApiDocument.Parse(
                (
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new RouteGroup("/orders",
                                    new Get("/", (int page, string? word) => new Order(Guid.Empty)),
                                    new Get("/{id:guid}", (Guid id) => new Order(id)),
                                    new Put("/{id:guid}", (Guid id, NewOrder order) => order),
                                    new Delete("/{id:guid}", (Guid id) => Results.NoContent())
                                ),
                                new Get("/files/{*path}", (string path) => path),
                                new Post("/trays", Task<Tray> (Tray tray) => Task.FromResult(tray)),
                                new Patch("/tallies", (Tally[] tallies) => tallies),
                                new Closed(
                                    new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                                    new Get("/me", (User user) => user)
                                ).Described(),
                                new ProviderRoutes(
                                    new OpenIdLogin(new ShopSettings()),
                                    new Open(
                                        new RoleAccess("admin"),
                                        new Get("/staff", (double? size) => size)
                                    )
                                ).Described(),
                                new Closed(new ShopTokenLogin(), new Get("/token", () => 3))
                                    .Described()
                            )
                        )
                    ).Answer("/openapi.json")
                ).Body,
                "json"
            );

        Assert.Equal(
            (0, 0, 8),
            (parsed.Diagnostic?.Errors.Count, parsed.Diagnostic?.Warnings.Count, parsed.Document?.Paths.Count)
        );
    }

    [Fact]
    public async Task IsValidWithSeveralNamesForOneValue() =>
        Assert.Equal(
            0,
            OpenApiDocument.Parse(
                (
                    await new DescriptionAnswers(
                        new RouteGroup("/orders",
                            new Get("/{id:int}", (int id) => id),
                            new Get("/{name}", (string name) => name),
                            new Put("/{number}", (int number) => number)
                        )
                    ).Answer("/openapi.json")
                ).Body,
                "json"
            ).Diagnostic?.Errors.Count
        );

    [Fact]
    public async Task GivesOneValueOneName() =>
        Assert.Equal(
            """[{"name":"customer","in":"path","required":true,"schema":{"type":"string"}},{"name":"id","in":"path","required":true,"schema":{"type":"string"}},{"name":"page","in":"query","required":true,"schema":{"type":"string"}}]""",
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Get("/{customer}/orders/{id}", (string customer, string id) => customer + id),
                        new Put("/{id}/orders/{number}", (string id, string number, string page) => id + number + page)
                    ),
                    "paths",
                    "/{customer}/orders/{id}",
                    "put",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("/orders/{id:int}", "/orders/{name}")]
    [InlineData("/orders/{id:int}", "/orders/{id:guid}")]
    public async Task LogsRoutesOpenApiCannotTellApart(string path, string otherPath)
    {
        var log = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new OpenApiRoute(),
                    new Get(path, () => "Green tea"),
                    new Get(otherPath, () => "Black tea")
                ),
                new AsIngredient(builder =>
                    builder.Logging.AddProvider(new GivenLoggerProvider(new MessageNotingLogger(log)))
                )
            )
        ).Answer("/openapi.json");

        Assert.Contains(
            log,
            line => line.Contains($"only one of the routes {path}, {otherPath} for GET /orders/{{}}")
        );
    }

    [Theory]
    [InlineData("/tea", "get")]
    [InlineData("/shop", "post")]
    [InlineData("/shop/orders/{id}", "put")]
    [InlineData("/shop/orders/{id}", "patch")]
    [InlineData("/shop/orders/{id}", "delete")]
    [InlineData("/closed", "get")]
    [InlineData("/closed/open", "get")]
    public async Task ListsEachRoute(string path, string method) =>
        Assert.NotEqual(
            "",
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Get("/tea", () => "Green tea"),
                        new RouteGroup("/shop",
                            new Post("/", () => "Green tea"),
                            new Uncompressed(
                                new RouteGroup("/orders/{id}",
                                    new Put("/", (int id) => id),
                                    new Patch("/", (int id) => id),
                                    new Delete("/", (int id) => id)
                                )
                            )
                        ),
                        new Closed(
                            new ShopTokenLogin(),
                            new RouteGroup("/closed",
                                new Get("/", () => "Green tea"),
                                new Open(new EveryoneAccess(), new Get("/open", () => "Green tea"))
                            )
                        )
                    ),
                    "paths",
                    path,
                    method
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesValuesOfPathAndQuery() =>
        Assert.Equal(
            """
            [{"name":"id","in":"path","required":true,"schema":{"type":"string","format":"uuid"}},{"name":"page","in":"query","required":true,"schema":{"type":"integer","format":"int32"}},{"name":"word","in":"query","schema":{"type":"string"}}]
            """,
            (
                await new DescriptionAnswers(
                    new Get("/orders/{id:guid}", (Guid id, int page, string? word) => $"{id} {page} {word}"),
                    "paths",
                    "/orders/{id}",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("parameters")]
    [InlineData("requestBody")]
    public async Task LeavesOutWhatNoCallerSends(string part) =>
        Assert.Equal(
            "",
            (
                await new DescriptionAnswers(
                    new Closed(
                        new ShopTokenLogin(),
                        new Post("/orders", (User user, HttpContext request, CancellationToken cancel) => user.Name)
                    ),
                    "paths",
                    "/orders",
                    "post",
                    part
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesValueOfPathThatNoFunctionTakes() =>
        Assert.Equal(
            """[{"name":"customer","in":"path","required":true,"schema":{"type":"string"}}]""",
            (
                await new DescriptionAnswers(
                    new RouteGroup("/{customer}", new Get("/help", () => "Green tea")),
                    "paths",
                    "/{customer}/help",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesBody() =>
        Assert.Equal(
            """{"content":{"application/json":{"schema":{"$ref":"#/components/schemas/NewOrder"}}},"required":true}""",
            (
                await new DescriptionAnswers(
                    new Post("/orders", (NewOrder order) => order.Item),
                    "paths",
                    "/orders",
                    "post",
                    "requestBody"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesAnswer() =>
        Assert.Equal(
            """{"200":{"description":"OK","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders", () => Task.FromResult(new Order(Guid.Empty))),
                    "paths",
                    "/orders",
                    "get",
                    "responses"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesListWithoutItsFields() =>
        Assert.Equal(
            """{"type":"array"}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders", AsyncEnumerable.Empty<Order>()),
                    "paths",
                    "/orders",
                    "get",
                    "responses",
                    "200",
                    "content",
                    "application/json",
                    "schema"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesItemsOfListFromFunction() =>
        Assert.Equal(
            """{"type":"array","items":{"$ref":"#/components/schemas/Order"}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders", AsyncEnumerable.Empty<Order>),
                    "paths",
                    "/orders",
                    "get",
                    "responses",
                    "200",
                    "content",
                    "application/json",
                    "schema"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("get", """{"200":{"description":"OK","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}},"404":{"description":"Not Found"}}""")]
    [InlineData("post", """{"201":{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}}}""")]
    [InlineData("delete", """{"204":{"description":"No Content"}}""")]
    public async Task NamesEachStatusOfTypedResults(string method, string statuses) =>
        Assert.Equal(
            statuses,
            (
                await new DescriptionAnswers(
                    new RouteGroup("/orders",
                        new Get("/{id}",
                            Results<Ok<Order>, NotFound> (Guid id) =>
                                id == Guid.Empty
                                    ? TypedResults.NotFound()
                                    : TypedResults.Ok(new Order(id))
                        ),
                        new Post("/{id}", (Guid id) => TypedResults.Created($"/orders/{id}", new Order(id))),
                        new Delete("/{id}", (Guid id) => TypedResults.NoContent())
                    ),
                    "paths",
                    "/orders/{id}",
                    method,
                    "responses"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("Cup", """["tea","sugars","size"]""")]
    [InlineData("Tally", """["cups"]""")]
    public async Task RequiresWhatStrictJsonRequires(string record, string values) =>
        Assert.Equal(
            values,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Post("/cups", (Cup cup) => cup.Tea),
                        new Post("/tallies", (Tally tally) => tally.Cups)
                    ),
                    "components",
                    "schemas",
                    record,
                    "required"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task KeepsTextOfNumbersWrittenAsText() =>
        Assert.Equal(
            """["integer","string"]""",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new Post("/tallies", (Tally tally) => tally)
                            ),
                            new JsonRules(
                                new GivenJsonRules(options => options.NumberHandling = JsonNumberHandling.WriteAsString)
                            )
                        )
                    ),
                    "components",
                    "schemas",
                    "Tally",
                    "properties",
                    "cups",
                    "type"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("/customers", """[{"BasicAuthLogin":[]}]""")]
    [InlineData("/partners", """[{"BasicAuthLogin2":[]}]""")]
    [InlineData("/people", """[{"OpenIdLogin":[]}]""")]
    [InlineData("/staff", """[{"OpenIdLogin2":[]}]""")]
    [InlineData("/help", "")]
    [InlineData("/tea", "")]
    public async Task NamesLoginOfRoute(string path, string login) =>
        Assert.Equal(
            login,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Get("/tea", () => "Green tea"),
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                            new Get("/customers", () => "Green tea"),
                            new Open(new EveryoneAccess(), new Get("/help", () => "Green tea"))
                        ),
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))),
                            new Get("/partners", () => "Green tea")
                        ),
                        new ProviderRoutes(new OpenIdLogin(new ShopSettings()), new Get("/people", () => "Green tea")),
                        new ProviderRoutes(
                            new OpenIdLogin("staff", new ShopSettings()),
                            "/staff/login",
                            "/staff/logout",
                            new Open(new RoleAccess("admin"), new Get("/staff", () => "Green tea"))
                        )
                    ),
                    "paths",
                    path,
                    "get",
                    "security"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task SaysHowToLogIn() =>
        Assert.Equal(
            """
            {"BasicAuthLogin":{"type":"http","scheme":"basic"},"OpenIdLogin":{"type":"apiKey","name":".AspNetCore.OpenIdLogin%20staff","in":"cookie"},"Shop_token":{"type":"apiKey","name":"Authorization","in":"header"}}
            """,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                            new Get("/customers", () => "Green tea")
                        ),
                        new ProviderRoutes(
                            new OpenIdLogin("staff", new ShopSettings()),
                            "/staff/login",
                            "/staff/logout",
                            new Get("/staff", () => "Green tea")
                        ),
                        new Closed(new ShopTokenLogin(), new Get("/token", () => "Green tea"))
                    ),
                    "components",
                    "securitySchemes"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesClientOfEachApiKey() =>
        Assert.Equal(
            """
            {"ApiKeyLogin-Till":{"type":"http","scheme":"bearer"},"ApiKeyLogin-Tea-house":{"type":"http","scheme":"bearer"}}
            """,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Closed(
                            new ApiKeyLogin("Till", new GivenSettings(("Till", "green"))),
                            new Get("/prices", () => "Green tea")
                        ),
                        new Closed(
                            new ApiKeyLogin("Tea house", new GivenSettings(("Tea house", "black"))),
                            new Get("/stock", () => "Green tea")
                        )
                    ),
                    "components",
                    "securitySchemes"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task TakesWhatLoginOfAppSaysOfItself() =>
        Assert.Equal(
            """{"Shop_token":{"type":"http","scheme":"bearer"}}""",
            (
                await new DescriptionAnswers(
                    new Closed(
                        new BearerLogin(new ShopTokenLogin()),
                        new Get("/token", () => "Green tea")
                    ),
                    "components",
                    "securitySchemes"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("/ruled", """[{"Cookies":[]}]""")]
    [InlineData("/required", """[{"Cookies":[]}]""")]
    [InlineData("/cookie", "")]
    public async Task NamesLoginOfAppForRouteWithRule(string path, string login) =>
        Assert.Equal(
            login,
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new CookieRoute("Cookies"),
                        new Get("/ruled", [Authorize] () => "Green tea"),
                        new Get("/required", [LoginRequirementData] () => "Green tea")
                    ),
                    "paths",
                    path,
                    "get",
                    "security"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NamesNoLoginThatNobodyHas() =>
        Assert.Equal(
            "",
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Closed(new ShopTokenLogin(), new Get("/orders", () => "Green tea")),
                        new Get("/ruled", [Authorize] () => "Green tea")
                    ),
                    "paths",
                    "/ruled",
                    "get",
                    "security"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("/orders", "401", true)]
    [InlineData("/orders", "403", false)]
    [InlineData("/articles", "401", true)]
    [InlineData("/articles", "403", true)]
    [InlineData("/help", "401", false)]
    [InlineData("/help", "403", false)]
    public async Task NamesRefusals(string path, string status, bool named) =>
        Assert.Equal(
            named,
            (
                await new DescriptionAnswers(
                    new Closed(
                        new ShopTokenLogin(),
                        new Get("/orders", () => "Green tea"),
                        new Open(new RoleAccess("editor"), new Get("/articles", () => "Green tea")),
                        new Open(new EveryoneAccess(), new Get("/help", () => "Green tea"))
                    ),
                    "paths",
                    path,
                    "get",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body.Length > 0
        );

    [Theory]
    [InlineData("/login")]
    [InlineData("/logout")]
    [InlineData("/openapi.json")]
    [InlineData("/internal")]
    public async Task LeavesOutWhatNoClientCalls(string path) =>
        Assert.Equal(
            "",
            (
                await new DescriptionAnswers(
                    new ProviderRoutes(
                        new OpenIdLogin(new ShopSettings()),
                        new Get("/orders", () => "Green tea"),
                        new Get("/internal", [ExcludeFromDescription] () => "Green tea")
                    ),
                    "paths",
                    path
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("/", "get", "get")]
    [InlineData("/orders", "get", "getOrders")]
    [InlineData("/orders", "post", "postOrders")]
    [InlineData("/orders/{id}", "get", "getOrdersById")]
    [InlineData("/orders/by/id", "get", "getOrdersById2")]
    [InlineData("/orders/{orderId}/line-items", "delete", "deleteOrdersByOrderIdLineItems")]
    [InlineData("/named", "get", "allTeas")]
    [InlineData("/teas", "get", "getTeas2")]
    [InlineData("/named/late", "get", "getTeas")]
    public async Task NamesEachOperationOnce(string path, string method, string name) =>
        Assert.Equal(
            $"\"{name}\"",
            (
                await new DescriptionAnswers(
                    new JoinedRoute(
                        new Get("/", () => "Green tea"),
                        new RouteGroup("/orders",
                            new Get("/", () => "Green tea"),
                            new Post("/", () => "Green tea"),
                            new Get("/{id}", (int id) => id),
                            new Get("/by/id", () => "Green tea"),
                            new Delete("/{orderId}/line-items", (int orderId) => orderId)
                        ),
                        new RouteGroup("/named",
                            new Get("/", [EndpointName("allTeas")] () => "Green tea"),
                            new Get("/late", [EndpointName("getTeas")] () => "Green tea")
                        ),
                        new Get("/teas", () => "Green tea")
                    ),
                    "paths",
                    path,
                    method,
                    "operationId"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task IsClosedInsideClosed() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                                new OpenApiRoute()
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Status
        );

    [Fact]
    public async Task RefusesOtherRouteWithItsPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/openapi.json", () => "Green tea"),
                    new OpenApiRoute()
                )
            );

        Assert.Equal(
            "The route GET /openapi.json belongs to the description of the API, and another route has the same path. "
            + "Name another path for one of them.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("3.0")]
    [InlineData("3.1")]
    public async Task IsValidInEachVersion(string version)
    {
        var parsed =
            OpenApiDocument.Parse(
                (
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(new VersionFeature(version)),
                                new Post("/cups", (Cup cup) => cup),
                                new ProviderRoutes(
                                    new OpenIdLogin(new ShopSettings()),
                                    new Get("/orders/{id}", (Guid id) => new Order(id))
                                ).Described()
                            )
                        )
                    ).Answer("/openapi.json")
                ).Body,
                "json"
            );

        Assert.Equal(
            (version, 0),
            ($"{parsed.Diagnostic?.SpecificationVersion}".Replace("OpenApi", "").Replace("_", "."), parsed.Diagnostic?.Errors.Count)
        );
    }

    [Fact]
    public async Task TakesFeature() =>
        Assert.Equal(
            "\"Shop\"",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(new Routes(new OpenApiRoute(new ShopTitleFeature())))
                    ),
                    "info",
                    "title"
                ).Answer("/openapi.json")
            ).Body
        );
}
