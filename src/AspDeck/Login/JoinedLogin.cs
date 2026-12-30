using AspDeck.Route;

namespace AspDeck.Login;

/// <summary>
/// Several logins as one, where any of them lets a caller in.
/// </summary>
// The app doesn't start if there are no logins in it. If a caller is logged in with several of them, the user of the last
// one counts.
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
