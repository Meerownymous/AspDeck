using AspDeck.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.OpenId;

/// <summary>
/// Answer that sends a user to the provider of the given login, and then to the page in returnUrl.
/// </summary>
public sealed class LoginAnswer(OpenIdLogin login) : HttpAnswerEnvelope(
    new LoginPartAnswer(
        login,
        nameof(LoginAnswer),
        new PageVerifyingAnswer((request, page) =>
            request.ChallengeAsync(
                request.RequestServices.GetRequiredKeyedService<string>(
                    login
                        .Schemes()
                        .Single()
                ),
                new AuthenticationProperties { RedirectUri = page }
            )
        )
    )
);
