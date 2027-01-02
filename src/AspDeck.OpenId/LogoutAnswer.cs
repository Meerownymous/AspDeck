using AspDeck.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.OpenId;

/// <summary>
/// Answer that ends the given login in the app and at its provider, and then leads to the page in returnUrl.
/// </summary>
// It only works behind a Post. Otherwise another website could log a user out with a link.
public sealed class LogoutAnswer(OpenIdLogin login) : HttpAnswerEnvelope(
    new LoginPartAnswer(
        login,
        nameof(LogoutAnswer),
        new PageVerifyingAnswer((request, page) =>
            LogOut(
                request,
                login
                    .Schemes()
                    .Single(),
                page
            )
        )
    )
)
{
    private static async Task LogOut(HttpContext request, string scheme, string page)
    {
        request.Response.Redirect(page);
        var login = await request.AuthenticateAsync(scheme);
        if (login.Succeeded)
        {
            await request.SignOutAsync(scheme);
            await EndProviderSession(request, scheme, page);
        }
    }

    private static async Task EndProviderSession(HttpContext request, string scheme, string page)
    {
        try
        {
            await request.SignOutAsync(
                request.RequestServices.GetRequiredKeyedService<string>(scheme),
                new AuthenticationProperties { RedirectUri = page }
            );
        }
        catch (InvalidOperationException exception)
        {
            request.RequestServices
                .GetRequiredService<ILogger<OpenIdLogin>>()
                .LogWarning(exception, "The provider did not end its session at a logout.");
        }
    }
}
