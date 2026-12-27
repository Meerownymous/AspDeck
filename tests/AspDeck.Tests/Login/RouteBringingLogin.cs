using AspDeck.Login;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that adds the given route to an app.
/// </summary>
public sealed class RouteBringingLogin(IRoute route) : LoginEnvelope(() => route, () => ["Brought"], _ => false);
