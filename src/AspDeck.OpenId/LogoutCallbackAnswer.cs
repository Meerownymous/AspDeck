using AspDeck.Http;
using Microsoft.AspNetCore.Http;

namespace AspDeck.OpenId;

/// <summary>
/// Answer to a user who comes back from the provider after a logout.
/// </summary>
public sealed class LogoutCallbackAnswer(OpenIdLogin login) : HttpAnswerEnvelope(
    new LoginPartAnswer(
        login,
        nameof(LogoutCallbackAnswer),
        new AsHttpAnswer(() => Results.NotFound())
    )
);
