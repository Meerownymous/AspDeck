using AspDeck;
using AspDeck.Login;
using AspDeck.Route;

namespace Shop;

/// <summary>
/// Several logins as one, any of which lets a caller in.
/// </summary>
public sealed class JoinedLogin(params ILogin[] logins) : LoginEnvelope(
    () =>
        new JoinedRoute(
            logins
                .Select(login => login.Route())
                .ToArray()
        ),
    () =>
        logins
            .SelectMany(login => login.Schemes())
            .ToArray(),
    caller => logins.Any(login => login.Knows(caller))
);
