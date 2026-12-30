using AspDeck.Route;

namespace AspDeck.Login;

/// <summary>
/// Several logins as one, any of which lets a caller in.
/// </summary>
// An empty one keeps the app from starting.
// A caller who comes in by several of them is the user of the last one.
public sealed class JoinedLogin(params ILogin[] logins) : LoginEnvelope(
    () =>
        logins.Length > 0
            ? new JoinedRoute(
                logins
                    .Select(login => new LoginRoute(login))
                    .ToArray<IRoute>()
            )
            : throw new InvalidOperationException(
                $"A {nameof(JoinedLogin)} has no login, so it lets nobody in. Give it one."
            ),
    () =>
        logins
            .SelectMany(login => login.Schemes())
            .Distinct()
            .ToArray(),
    caller => logins.Any(login => login.Knows(caller))
);
