using System.Net;
using AspDeck.Access;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenApi;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class LoggedInUserTests
{
    [Fact]
    public async Task HandsUserToMethod() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"ben 7\""),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ben"),
                    new Routes(
                        new Closed(
                            new CookieReadingLogin(),
                            new Get("/orders/{number}")
                                .Taking(new LoggedInUser(), new RouteValue<int>("number"))
                                .Responding((user, number) => $"{user.Name} {number}", new Ok200())
                        )
                    )
                )
            ).Answer("/orders/7")
        );

    [Fact]
    public async Task HandsUserToUseCase() =>
        Assert.Contains(
            """
            "name":"ben"
            """,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ben"),
                        new Routes(
                            new Closed(
                                new CookieReadingLogin(),
                                new Get("/me",
                                    new WishNoting<User>([])
                                        .Taking(new LoggedInUser())
                                        .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                                )
                            )
                        )
                    )
                ).Answer("/me")
            ).Body
        );

    [Theory]
    [InlineData("method", "alone")]
    [InlineData("method", "in a group")]
    [InlineData("method", "in an Open")]
    [InlineData("method", "in an Open of a Closed")]
    [InlineData("method with two values", "alone")]
    [InlineData("method with two values", "in an Open of a Closed")]
    [InlineData("use case", "alone")]
    [InlineData("use case", "in a group")]
    [InlineData("use case", "in an Open")]
    [InlineData("use case", "in an Open of a Closed")]
    public async Task StopsStartInRouteForEveryone(string receiver, string place)
    {
        IRoute route =
            receiver switch
            {
                "method" =>
                    new Post("/me")
                        .Taking(new LoggedInUser())
                        .Responding(user => user.Name, new Ok200()),
                "method with two values" =>
                    new Post("/me")
                        .Taking(new LoggedInUser(), new JsonBody<NewParcel>())
                        .Responding((user, _) => user.Name, new Ok200()),
                _ =>
                    new Post("/me",
                        new WishNoting<User>([])
                            .Taking(new LoggedInUser())
                            .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                    )
            };
        using var app =
            new TestedApp(
                new Routes(
                    place switch
                    {
                        "alone" => route,
                        "in a group" => new RouteGroup("/", route),
                        "in an Open" => new Open(new EveryoneAccess(), route),
                        _ =>
                            new Closed(
                                new CookieReadingLogin(),
                                new Open(new EveryoneAccess(), route)
                            )
                    }
                )
            );

        Assert.Equal(
            "The route HTTP: POST /me takes a User and is open for everyone. "
            + "Put a Closed with a login around it, or leave the User out.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task IsDescribedAsUserOfFunction()
    {
        var expected =
            await new DescriptionAnswers(
                new Closed(
                    new ShopTokenLogin(),
                    new Post("/me", (User user) => TypedResults.Ok(user.Name))
                ),
                "paths",
                "/me",
                "post"
            ).Answer("/openapi.json");

        Assert.Equal(
            expected,
            await new DescriptionAnswers(
                new Closed(
                    new ShopTokenLogin(),
                    new Post("/me")
                        .Taking(new LoggedInUser())
                        .Responding(user => user.Name, new Ok200())
                ),
                "paths",
                "/me",
                "post"
            ).Answer("/openapi.json")
        );
    }
}
