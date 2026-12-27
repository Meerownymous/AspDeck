using System.Security.Claims;
using System.Text.Encodings.Web;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Testing;

/// <summary>
/// Login that runs every request as one user with the given roles.
/// </summary>
// A Closed takes it in place of the login it was given.
// A route that names a login of its own by an [Authorize] still asks for that login.
// A request the user has no access to gets 403, also in an app that would redirect it.
public sealed class TestLogin(string userName, params string[] roles) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "test user",
        nameof(TestLogin),
        new AsIngredient(builder =>
            builder.Services
                .AddSingleton(new TestUser(userName, roles))
                .AddKeyedSingleton<ILogin>(typeof(Closed), new UserLogin())
                // It runs behind the settings of the app, so it replaces the default login of the app in every order.
                .PostConfigure<AuthenticationOptions>(AddSchemeAsDefault)
                .AddAuthentication()
        )
    )
)
{
    private const string SCHEME = nameof(TestLogin);

    private static void AddSchemeAsDefault(AuthenticationOptions options)
    {
        // ASP.NET takes the only scheme of an app as its default, and a second scheme would end that.
        if (string.IsNullOrEmpty(options.DefaultScheme) && options.Schemes.Count() == 1)
            options.DefaultScheme = options.Schemes.Single().Name;
        options.AddScheme(SCHEME, scheme => scheme.HandlerType = typeof(TestAuthentication));
        options.DefaultAuthenticateScheme = SCHEME;
        options.DefaultForbidScheme = SCHEME;
    }

    private sealed class UserLogin() : LoginEnvelope(
        () => new JoinedRoute(),
        () => [SCHEME],
        caller => caller.Identities.Any(identity => identity.AuthenticationType == SCHEME)
    );

    private sealed record TestUser(string Name, string[] Roles);

    private sealed class TestAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        TestUser user
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(
                AuthenticateResult.Success(
                    new AuthenticationTicket(
                        new ClaimsPrincipal(
                            new ClaimsIdentity(
                                [
                                    new Claim(ClaimTypes.NameIdentifier, user.Name),
                                    new Claim(ClaimTypes.Name, user.Name),
                                    .. user.Roles.Select(role => new Claim(ClaimTypes.Role, role))
                                ],
                                SCHEME
                            )
                        ),
                        SCHEME
                    )
                )
            );
    }
}
