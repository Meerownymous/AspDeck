using AspDeck.Request;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 403 to a request the rule of the app refuses.
/// </summary>
// Without a rule, an app with a login by cookie has a SameOriginRule, and any other app checks nothing.
// The websites in AllowedOrigins pass that SameOriginRule.
public sealed class RequestCheck() : IngredientEnvelope(
    new AsIngredient(
        Place.Login,
        app =>
        {
            foreach (var rule in FirstRule(app.Services))
                AddCheck(app, rule);
        }
    )
)
{
    private static IEnumerable<IRequestRule> FirstRule(IServiceProvider services) =>
        services
            .GetServices<IRequestRule>()
            .Concat(
                BuiltInRules(services)
            ).Take(1);

    private static IRequestRule[] BuiltInRules(IServiceProvider services) =>
        HasCookieLogin(services)
            ?
            [
                new OriginAllowingRule(
                    new SameOriginRule(),
                    services
                        .GetKeyedServices<string>(typeof(AllowedOrigins))
                        .ToArray()
                )
            ]
            : [];

    private static bool HasCookieLogin(IServiceProvider services) =>
        services
            .GetRequiredService<IServiceProviderIsService>()
            .IsService(typeof(IPostConfigureOptions<CookieAuthenticationOptions>));

    private static void AddCheck(WebApplication app, IRequestRule rule) =>
        app.Use(async (HttpContext request, RequestDelegate next) =>
            {
                if (await rule.Allows(request))
                    await next(request);
                else
                    Refuse(request);
            }
        );

    private static void Refuse(HttpContext request)
    {
        request.Response.StatusCode = StatusCodes.Status403Forbidden;
        request.RequestServices
            .GetRequiredService<ILogger<RequestCheck>>()
            .LogInformation(
                "The app refused {Method} {Path} of the origin \"{Origin}\".",
                request.Request.Method,
                request.Request.Path,
                $"{request.Request.Headers.Origin}"
            );
    }
}
