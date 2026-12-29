using System.Collections;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Request;

/// <summary>
/// Origins of the websites whose pages may send a cookie to the app.
/// </summary>
public sealed class CookieSendingOrigins(IServiceProvider services) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator() =>
        services
            .GetKeyedServices<CorsPolicy>(typeof(AllowedOrigins))
            .Where(policy => policy.SupportsCredentials)
            .SelectMany(_ => services.GetKeyedServices<string>(typeof(AllowedOrigins)))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
