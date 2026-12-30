using AspDeck.Login;
using AspDeck.Setting;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login for a single client with the given id and secret.
/// </summary>
public sealed class GivenClientLogin(string clientId, string secret) : LoginEnvelope(
    new BasicAuthLogin(
        new GivenSettings(("ClientId", clientId), ("Secret", secret))
    )
);
