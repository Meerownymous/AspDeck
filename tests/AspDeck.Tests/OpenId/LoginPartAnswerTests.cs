using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.OpenId;

public sealed class LoginPartAnswerTests
{
    [Theory]
    [InlineData(0, "GET /login cannot be built. Its LoginAnswer is in a Closed")]
    [InlineData(1, "POST /login/callback cannot be built. Its LoginCallbackAnswer is in a Closed")]
    [InlineData(2, "POST /logout cannot be built. Its LogoutAnswer is in a Closed")]
    [InlineData(3, "GET /logout/callback cannot be built. Its LogoutCallbackAnswer is in a Closed")]
    public async Task RefusesClosedAroundIt(int closedIndex, string reason)
    {
        var login = new OpenIdLogin(new ShopSettings());
        IRoute[] routes =
        [
            new Get("/login", new LoginAnswer(login)),
            new Post("/login/callback", new LoginCallbackAnswer(login)),
            new Post("/logout", new LogoutAnswer(login)),
            new Get("/logout/callback", new LogoutCallbackAnswer(login))
        ];
        using var app =
            new TestedApp(
                new Routes(
                    [
                        .. routes.Where((_, index) => index != closedIndex),
                        new Closed(login, routes[closedIndex])
                    ]
                )
            );

        Assert.Contains(
            reason,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesLoginWithoutClosed()
    {
        using var app =
            new TestedApp(
                new Routes(new ProviderPages(new OpenIdLogin(new ShopSettings())))
            );

        Assert.Contains(
            "No Closed has the login OpenIdLogin.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
