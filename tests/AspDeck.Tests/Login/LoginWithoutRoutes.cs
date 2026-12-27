using AspDeck.Login;
using AspDeck.Route;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that brings its services and no route.
/// </summary>
public sealed class LoginWithoutRoutes(ILogin inner) : LoginEnvelope(
    () =>
        new AsRoute(
            inner
                .Route()
                .Configure
        ),
    inner.Schemes,
    inner.Knows
);
