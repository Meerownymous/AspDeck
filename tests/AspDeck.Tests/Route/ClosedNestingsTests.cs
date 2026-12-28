using System.Net;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class ClosedNestingsTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task LetInCallersOfTheirLoginAlone(bool cookiesAreForApp, bool closedIsFirst)
    {
        // Everyone with a login has the role admin, so the login alone decides.
        const int DEPTH = 2;
        var mistakes = new List<string>();
        var nestings =
            new ClosedNestings(DEPTH)
                .ToArray();
        var login =
            new BasicAuthLogin(
                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
            );
        IRoute[] routes =
        [
            new JoinedRoute(
                nestings
                    .Select(IRoute (blocks, index) => new RouteGroup($"/{index}", new NestedRoute(blocks, login)))
                    .ToArray()
            ),
            new Closed(
                new BasicAuthLogin(
                    new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                ),
                new Get("/bob", () => "Green tea")
            ),
            cookiesAreForApp
                ? new CookieRoute("Cookies", "admin")
                : new Closed(
                    new RoleGivingCookieLogin("admin"),
                    new Get("/cem", () => "Green tea")
                )
        ];
        using var app =
            new TestedApp(
                new Routes(
                    closedIsFirst ? routes : [.. routes.Reverse()]
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddSingleton<IClaimsTransformation>(new RoleGivingTransformation("admin"))
                        .AddAuthorization(options =>
                            options.AddPolicy("any", policy => policy.RequireAssertion(_ => true))
                        )
                )
            );
        await app.StartAsync();
        using var guest = app.GetTestClient();
        using var signedIn = await guest.GetAsync("/cookie");
        foreach (
            var (credentials, cookies, isOwnClient) in
            new (string, IEnumerable<string>, bool)[]
            {
                ("", [], false),
                ("ada:green tea", [], true),
                ("ada:black tea", [], false),
                ("bob:black tea", [], false),
                ("", signedIn.Headers.GetValues("Set-Cookie"), false),
                ("ada:green tea", signedIn.Headers.GetValues("Set-Cookie"), true),
                ("ada:black tea", signedIn.Headers.GetValues("Set-Cookie"), false),
                ("bob:black tea", signedIn.Headers.GetValues("Set-Cookie"), false)
            }
        )
        {
            using var client = app.GetTestClient();
            client.DefaultRequestHeaders.Add("Cookie", cookies);
            if (credentials.Length > 0)
                client.DefaultRequestHeaders.Add("Authorization", $"Basic {new Base64Encoded(credentials).Str()}");
            foreach (var (index, blocks) in nestings.Index())
            {
                var isForEveryone =
                    blocks[^1] == "Get"
                    && blocks.Contains("OpenForAdmin") is false
                    // An Open around the Closed opens nothing inside.
                    && blocks
                        .SkipWhile(block => block != "Closed")
                        .Contains("OpenForEveryone");
                var groups = blocks.Count(block => block == "RouteGroup");
                using var response =
                    await client.GetAsync($"/{index}{string.Concat(Enumerable.Repeat("/group", groups))}");
                if (response.StatusCode == HttpStatusCode.OK != (isOwnClient || isForEveryone))
                    mistakes.Add($"{string.Join(" > ", blocks)} for \"{credentials}\": {response.StatusCode}");
            }
        }

        Assert.Empty(mistakes);
    }

    [Fact]
    public void CoverEveryPlaceOfClosed() =>
        // One nesting without another block, 2 * 3 with one and 3 * 9 with two, each with five kinds of route.
        Assert.Equal(
            (1 + 6 + 27) * 5,
            new ClosedNestings(2)
                .Select(blocks => string.Join(" > ", blocks))
                .Distinct()
                .Count()
        );

    [Fact]
    public void MissNoRouteAndNoLogin() =>
        // A new route or login of AspDeck joins ClosedNestings and NestedRoute, or ClosedTests first, and then this
        // list.
        Assert.Equal(
            [
                "AsRoute", "BasicAuthLogin", "Closed", "Delete", "Get", "HttpMethodRoute", "JoinedRoute", "LoginRoute", "Open",
                "Patch", "Post", "Put", "RouteGroup"
            ],
            typeof(IRoute).Assembly
                .GetExportedTypes()
                .Where(candidate => candidate is { IsClass: true, IsAbstract: false })
                .Where(candidate =>
                    candidate.IsAssignableTo(typeof(IRoute)) || candidate.IsAssignableTo(typeof(ILogin))
                ).Select(candidate => candidate.Name)
                .Order()
        );
}
