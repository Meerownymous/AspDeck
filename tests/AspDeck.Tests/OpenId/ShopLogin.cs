using AspDeck.Login;
using AspDeck.OpenId;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Login of the client shop at https://provider.example.
/// </summary>
public sealed class ShopLogin() : LoginEnvelope(
    new OpenIdLogin(new ShopSettings())
);
