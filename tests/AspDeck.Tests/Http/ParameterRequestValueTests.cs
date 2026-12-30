using System.ComponentModel.DataAnnotations;
using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class ParameterRequestValueTests
{
    [Fact]
    public async Task HandsOverUser() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"ben\""),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ben"),
                    new Routes(
                        new Closed(
                            new CookieReadingLogin(),
                            new Get("/me")
                                .Taking(new LoggedInUserValue())
                                .Responding(user => user.Name, new Ok200())
                        )
                    )
                )
            ).Answer("/me")
        );

    [Fact]
    public async Task RefusesUserOnOpenRouteBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/me")
                        .Taking(new LoggedInUserValue())
                        .Responding(user => user.Name, new Ok200())
                )
            );

        Assert.Contains(
            "/me takes a User and is open for everyone",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesBodyBehindJsonBodyBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/notes")
                        .Taking(
                            new JsonBody<string>(),
                            new ParameterRequestValue<string>(keep =>
                                ([FromBody] string note, HttpContext request) => keep(request, note)
                            )
                        ).Responding((_, note) => note, new Ok200())
                )
            );

        Assert.Equal(
            "The route POST /notes cannot be built. It takes the body twice. Take one record with all its values.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task ThrowsIfItsEndpointDoesNotKnowIt() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/me")
                                .Taking(new UnconfiguredValue<User>(new LoggedInUserValue()))
                                .Responding(user => user.Name, new Ok200())
                        )
                    )
                ).Answer("/me")
            ).Status
        );

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public async Task ValidatesAsFunctionDoes(int shelf)
    {
        var ingredients =
            new IIngredient[]
            {
                new ParameterValidation(),
                new Routes(
                    new Get("/function/{shelf}", ([Range(1, 9)] int shelf) => shelf),
                    new Get("/method/{shelf}")
                        .Taking(
                            new ParameterRequestValue<int>(keep =>
                                ([FromRoute, Range(1, 9)] int shelf, HttpContext request) => keep(request, shelf)
                            )
                        ).Responding(number => number, new Ok200())
                )
            };
        var expected =
            await new HostAnswers(
                new TestedApp(ingredients)
            ).Answer($"/function/{shelf}");

        Assert.Equal(
            expected,
            await new HostAnswers(
                new TestedApp(ingredients)
            ).Answer($"/method/{shelf}")
        );
    }

    [Fact]
    public async Task KeepsParallelRequestsApart()
    {
        var number = new RouteValue<int>("number");
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/one/{number}")
                        .Taking(number)
                        .Responding(found => found, new Ok200()),
                    new Get("/two/{number}")
                        .Taking(number)
                        .Responding(found => found, new Ok200())
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        var mistakes = 0;
        foreach (var round in Enumerable.Range(0, 20))
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var answers =
                Enumerable.Range(round * 16, 16)
                    .Select(async sent =>
                    {
                        await gate.Task;
                        return $"{sent}" == await client.GetStringAsync($"/{(sent % 2 == 0 ? "one" : "two")}/{sent}");
                    }).ToArray();
            gate.SetResult();
            mistakes += (await Task.WhenAll(answers)).Count(correct => correct is false);
        }

        Assert.Equal(0, mistakes);
    }

    [Fact]
    public async Task KeepsValuesOfTheSameKindApart() =>
        Assert.Equal(
            "\"tea milk\"",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/notes/{name}")
                                .Taking(new JsonBody<string>(), new RouteValue<string>("name"))
                                .Responding((note, name) => $"{note} {name}", new Ok200())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/notes/milk")
                    {
                        Content = new StringContent("\"tea\"", null, "application/json")
                    }
                )
            ).Body
        );

    [Fact]
    public async Task RefusesMissingValueBehindOneOfTheSameKind() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/notes/{name?}")
                                .Taking(new JsonBody<string>(), new RouteValue<string>("name"))
                                .Responding((_, name) => name, new Ok200())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/notes")
                    {
                        Content = new StringContent("\"tea\"", null, "application/json")
                    }
                )
            ).Status
        );
}
