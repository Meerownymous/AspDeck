using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.OpenId;

/// <summary>
/// Answer that is a part of a login and open to everyone.
/// </summary>
// The app doesn't start if the route is inside a Closed, or if no Closed has the login.
public sealed class LoginPartAnswer(ILogin login, string answerName, IHttpAnswer inner) : HttpAnswerEnvelope(
    inner.Function,
    endpoint =>
    {
        var scheme =
            login
                .Schemes()
                .Single();
        inner.Configure(endpoint);
        endpoint
            .AllowAnonymous()
            .ExcludeFromDescription()
            .WithMetadata(new LoginPart(scheme, answerName), new PathOwner("a login"))
            .Finally(route =>
                {
                    RefuseClosed(route, answerName);
                    RefuseUnknownLogin(route.ApplicationServices, scheme);
                }
            );
    }
)
{
    private static void RefuseClosed(EndpointBuilder route, string answerName)
    {
        if (
            route.Metadata
                .OfType<ILogin>()
                .Any()
        )
            throw new InvalidOperationException(
                $"Its {answerName} is in a Closed, which only lets in users with a login. Write the route next to the Closed."
            );
    }

    private static void RefuseUnknownLogin(IServiceProvider services, string scheme)
    {
        if (
            services
                .GetKeyedServices<string>(scheme)
                .Any() is false
        )
            throw new InvalidOperationException(
                $"No Closed has the login {scheme}. Write one next to the route: new Closed(login, …)."
            );
    }
}
