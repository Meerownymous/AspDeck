using System.Net;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenApi;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class ClosedNestingsTests
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    [InlineData(false, false, true)]
    public async Task LetInCallersOfTheirLoginAlone(bool cookiesAreForApp, bool closedIsFirst, bool loginIsJoined)
    {
        const int DEPTH = 2;
        var mistakes = new List<string>();
        var nestings =
            new ClosedNestings(DEPTH)
                .ToArray();
        ILogin login =
            loginIsJoined
                ? new JoinedLogin(
                    new GivenClientLogin("eve", "white tea"),
                    new GivenClientLogin("ada", "green tea")
                )
                : new GivenClientLogin("ada", "green tea");
        IRoute[] routes =
        [
            new JoinedRoute(
                nestings
                    .Select(IRoute (blocks, index) => new RouteGroup($"/{index}", new NestedRoute(blocks, login)))
                    .ToArray()
            ),
            new Closed(
                new GivenClientLogin("bob", "black tea"),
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
            var caller in
            new (string, IEnumerable<string>, bool)[]
            {
                ("", [], false),
                ("ada:green tea", [], true),
                ("ada:black tea", [], false),
                ("eve:white tea", [], loginIsJoined),
                ("eve:green tea", [], false),
                ("bob:black tea", [], false),
                ("", signedIn.Headers.GetValues("Set-Cookie"), false),
                ("ada:green tea", signedIn.Headers.GetValues("Set-Cookie"), true),
                ("ada:black tea", signedIn.Headers.GetValues("Set-Cookie"), false),
                ("bob:black tea", signedIn.Headers.GetValues("Set-Cookie"), false)
            }
        )
        {
            mistakes.AddRange(
                await new NestingMistakes(app, nestings, caller)
                    .ToListAsync()
            );
        }

        Assert.Empty(mistakes);
    }

    [Theory]
    [InlineData(true, "none")]
    [InlineData(false, "none")]
    [InlineData(true, "smart")]
    [InlineData(false, "smart")]
    public async Task LetInPeopleOfTheirProviderLoginAlone(bool closedIsFirst, string rolesFrom)
    {
        const int DEPTH = 2;
        var mistakes = new List<string>();
        var nestings =
            new ClosedNestings(DEPTH)
                .ToArray();
        var login =
            rolesFrom == "smart"
                ? new OpenIdLogin(new ShopSettings())
                    .RolesFrom("roles")
                : new OpenIdLogin(new ShopSettings());
        IRoute[] routes =
        [
            new JoinedRoute(
                nestings
                    .Select(IRoute (blocks, index) => new RouteGroup($"/{index}", new NestedRoute(blocks, login)))
                    .ToArray()
            ),
            new ProviderPages(login),
            new ProviderRoutes(new OpenIdLogin("staff", new ShopSettings()), "/staff/login", "/staff/logout"),
            new CookieRoute("Cookies", "admin")
        ];
        using var provider = new ProviderApp("ada", "admin");
        using var app =
            new ProviderAskingApp(
                provider,
                new Routes(
                    closedIsFirst ? routes : [.. routes.Reverse()]
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options =>
                        options.AddPolicy("any", policy => policy.RequireAssertion(_ => true))
                    )
                )
            );
        await provider.StartAsync();
        await app.StartAsync();
        foreach (
            var (loginPath, isOwnCaller) in
            new[] { ("/unknown", false), ("/login", true), ("/staff/login", false), ("/cookie", false) }
        )
        {
            var cookies = new CookieContainer();
            await new BrowserAnswers(app, provider, cookies)
                .Answer(loginPath);
            mistakes.AddRange(
                await new NestingMistakes(
                    app,
                    nestings,
                    (
                        "",
                        cookies
                            .GetAllCookies()
                            .Select(cookie => $"{cookie}"),
                        isOwnCaller
                    )
                ).ToListAsync()
            );
        }

        Assert.Empty(mistakes);
    }

    [Fact]
    public void CoverEveryPlaceOfClosed() =>
        Assert.Equal(
            (1 + 18 + 243) * 5,
            new ClosedNestings(2)
                .Select(blocks => string.Join(" > ", blocks))
                .Distinct()
                .Count()
        );

    [Fact]
    public void MissNoRouteAndNoLogin() =>
        Assert.Equal(
            [
                "ApiKeyLogin", "AsRoute", "AuthorizationHeaderLogin", "BasicAuthLogin", "Closed", "Delete", "Described",
                "DistinctLogin",
                "DynamicEndpointRefusingRoute", "Get", "HttpMethodRoute", "Intercepted", "JoinedLogin", "JoinedRoute",
                "Limited", "LoginRoute", "MarkedRoute", "MarkReadingLogin", "Open", "OpenApiRoute", "OpenIdLogin", "Patch",
                "Post", "Put", "RespondingRoute`1", "RouteGroup", "TakingRoute`1", "Uncompressed",
                "Unlimited", "Unredirected"
            ],
            new[] { typeof(IRoute).Assembly, typeof(OpenApiRoute).Assembly, typeof(OpenIdLogin).Assembly }
                .SelectMany(assembly => assembly.GetExportedTypes())
                .Where(candidate => candidate is { IsClass: true, IsAbstract: false })
                .Where(candidate =>
                    candidate.IsAssignableTo(typeof(IRoute)) || candidate.IsAssignableTo(typeof(ILogin))
                ).Select(candidate => candidate.Name)
                .Order()
        );
}
