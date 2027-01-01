using System.Collections.Concurrent;
using System.Net;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Login;

public sealed class ApiKeyLoginTests
{
    [Theory]
    [InlineData("Bearer green-tea", HttpStatusCode.OK)]
    [InlineData("bearer green-tea", HttpStatusCode.OK)]
    [InlineData("Bearer black-tea", HttpStatusCode.Unauthorized)]
    [InlineData("Bearer green-tea-too", HttpStatusCode.Unauthorized)]
    [InlineData("Bearer ", HttpStatusCode.Unauthorized)]
    [InlineData("Bearer", HttpStatusCode.Unauthorized)]
    [InlineData("green-tea", HttpStatusCode.Unauthorized)]
    [InlineData("Basic green-tea", HttpStatusCode.Unauthorized)]
    [InlineData("Basic VGlsbDpncmVlbi10ZWE=", HttpStatusCode.Unauthorized)]
    public async Task LetsInItsKeyAlone(string authorization, HttpStatusCode expected)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/prices");
        request.Headers.TryAddWithoutValidation("Authorization", authorization);

        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new ApiKeyLogin("Till", new GivenSettings(("Till", "green-tea"))),
                                new Get("/prices", () => "Green tea")
                            )
                        )
                    )
                ).Answer(request)
            ).Status
        );
    }

    [Theory]
    [InlineData("/prices")]
    [InlineData("/prices?Till=green-tea")]
    [InlineData("/prices?access_token=green-tea")]
    public async Task IgnoresKeyOutsideOfHeader(string path) =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new ApiKeyLogin("Till", new GivenSettings(("Till", "green-tea"))),
                                new Get("/prices", () => "Green tea")
                            )
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("/prices", "green-tea", HttpStatusCode.OK)]
    [InlineData("/prices", "black-tea", HttpStatusCode.Unauthorized)]
    [InlineData("/stock", "green-tea", HttpStatusCode.Unauthorized)]
    [InlineData("/stock", "black-tea", HttpStatusCode.OK)]
    [InlineData("/teas", "green-tea", HttpStatusCode.OK)]
    [InlineData("/teas", "black-tea", HttpStatusCode.OK)]
    [InlineData("/teas", "white-tea", HttpStatusCode.Unauthorized)]
    public async Task OpensRoutesOfItsClosedAlone(string path, string key, HttpStatusCode expected)
    {
        var keys = new GivenSettings(("Till", "green-tea"), ("Warehouse", "black-tea"));

        Assert.Equal(
            expected,
            (
                await new KeySendingAnswers(
                    key,
                    new TestedApp(
                        new Routes(
                            new Closed(new ApiKeyLogin("Till", keys), new Get("/prices", () => "Green tea")),
                            new Closed(new ApiKeyLogin("Warehouse", keys), new Get("/stock", () => "Green tea")),
                            new Closed(
                                new JoinedLogin(
                                    new ApiKeyLogin("Till", keys),
                                    new ApiKeyLogin("Warehouse", keys)
                                ),
                                new Get("/teas", () => "Green tea")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );
    }

    [Fact]
    public async Task NamesUserAfterClient() =>
        Assert.Equal(
            """{"id":"ea47e621-a5e3-834d-8149-ceb803a003a6","name":"Till","email":""}""",
            (
                await new KeySendingAnswers(
                    "green-tea",
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new ApiKeyLogin("Till", new GivenSettings(("Till", "green-tea"))),
                                new Get("/me", (User user) => user)
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
            ).Body
        );

    [Fact]
    public async Task AsksForEachKindOfLoginOnce()
    {
        var keys = new GivenSettings(("Till", "green-tea"), ("Warehouse", "black-tea"));
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new JoinedLogin(
                            new ApiKeyLogin("Till", keys),
                            new ApiKeyLogin("Warehouse", keys),
                            new GivenClientLogin("ada", "green tea")
                        ),
                        new Get("/teas", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/teas");

        Assert.Equal(
            ["Basic", "Bearer"],
            response.Headers.WwwAuthenticate
                .Select(challenge => challenge.Scheme)
                .Order()
        );
    }

    [Theory]
    [InlineData("green-tea", 0)]
    [InlineData("black-tea", 0)]
    [InlineData("white-tea", 2)]
    public async Task LogsWrongKeyAlone(string key, int failures)
    {
        var notes = new ConcurrentQueue<string>();
        var keys = new GivenSettings(("Till", "green-tea"), ("Warehouse", "black-tea"));
        await new KeySendingAnswers(
            key,
            new NotingApp(
                notes,
                new Routes(
                    new Closed(
                        new JoinedLogin(
                            new ApiKeyLogin("Till", keys),
                            new ApiKeyLogin("Warehouse", keys)
                        ),
                        new Get("/teas", () => "Green tea")
                    )
                )
            )
        ).Answer(new HttpRequestMessage(HttpMethod.Get, "/teas"));

        Assert.Equal(
            failures,
            notes.Count(note => note.Contains("Failure message: The API key is wrong."))
        );
    }

    [Theory]
    [InlineData("Till", "", "The setting \"Till\" of the ApiKeyLogin is empty.")]
    [InlineData("Till", "  ", "The setting \"Till\" of the ApiKeyLogin begins or ends with whitespace, which gets lost in a request.")]
    [InlineData("Till", "green-tea\n", "The setting \"Till\" of the ApiKeyLogin begins or ends with whitespace, which gets lost in a request.")]
    [InlineData("Shop", "green-tea", "The setting \"Till\" is missing in the given settings.")]
    public async Task RefusesUnusableKeyBeforeStart(string name, string key, string message)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new ApiKeyLogin("Till", new GivenSettings((name, key)))
                    )
                )
            );

        Assert.Equal(
            message,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesKeyOfOtherClientBeforeStart()
    {
        var keys = new GivenSettings(("Till", "green-tea"), ("Warehouse", "green-tea"));
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(new ApiKeyLogin("Till", keys)),
                    new Closed(new ApiKeyLogin("Warehouse", keys))
                )
            );

        Assert.Equal(
            "The clients \"Till\" and \"Warehouse\" have the same credentials. Give each one its own.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task IgnoresSameCredentialsOfBasicAuth() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new KeySendingAnswers(
                    "ada:green-tea",
                    new TestedApp(
                        new Routes(
                            new Closed(new GivenClientLogin("ada", "green-tea")),
                            new Closed(
                                new ApiKeyLogin("Till", new GivenSettings(("Till", "ada:green-tea"))),
                                new Get("/prices", () => "Green tea")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/prices"))
            ).Status
        );

    [Fact]
    public async Task TakesPostOfOtherWebsite()
    {
        var request =
            new HttpRequestMessage(HttpMethod.Post, "/stock") { Headers = { { "Sec-Fetch-Site", "cross-site" } } };

        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new KeySendingAnswers(
                    "green-tea",
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new ApiKeyLogin("Till", new GivenSettings(("Till", "green-tea"))),
                                new Post("/stock", () => "Green tea")
                            )
                        )
                    )
                ).Answer(request)
            ).Status
        );
    }
}
