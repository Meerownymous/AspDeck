using AspDeck.Http;
using Microsoft.AspNetCore.Http;

namespace AspDeck.OpenId;

/// <summary>
/// Answer to a user who comes back from the provider after a login.
/// </summary>
public sealed class LoginCallbackAnswer(OpenIdLogin login) : HttpAnswerEnvelope(
    new LoginPartAnswer(
        login,
        nameof(LoginCallbackAnswer),
        new AsHttpAnswer(() => Results.NotFound())
    )
);
