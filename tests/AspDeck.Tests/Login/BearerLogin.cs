using AspDeck.Login;
using AspDeck.Route;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that claims to read a bearer token.
/// </summary>
public sealed class BearerLogin(ILogin inner) : LoginEnvelope(
    () =>
        new JoinedRoute(
            inner.Route(),
            new AsRoute(builder =>
                builder.Services.AddSingleton(new HttpAuthenticationScheme(inner.Schemes()[0], "bearer"))
            )
        ),
    inner.Schemes,
    inner.Knows
);
