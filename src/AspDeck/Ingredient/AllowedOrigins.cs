using AspDeck.Feature;
using AspDeck.Request;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Ingredient;

/// <summary>
/// Websites whose pages may call the app from a browser.
/// </summary>
// Each name is an origin, such as https://shop.example. A subdomain or another port needs its own name. A page of such a
// website may use every method and header, and acts for the user who is logged in. With NoCookies, it calls without the
// login cookie. It throws during configuration if there is no name, if a name isn't an origin, or if the app has a second
// AllowedOrigins.
public sealed class AllowedOrigins(string[] origins, params IFeature<CorsPolicy>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "calls from other websites",
        nameof(AllowedOrigins),
        new AsIngredient(
            builder =>
            {
                builder.Services
                    .AddCors()
                    .AddKeyedSingleton<CorsPolicy>(typeof(AllowedOrigins), (services, _) => Policy(services, features));
                foreach (var origin in OriginsOrThrow(origins))
                    builder.Services.AddKeyedSingleton<string>(typeof(AllowedOrigins), origin);
            },
            Place.AllowedOrigins,
            app =>
            {
                AddVary(app);
                app.UseMiddleware<CorsMiddleware>(
                    app.Services.GetRequiredKeyedService<CorsPolicy>(typeof(AllowedOrigins))
                );
            }
        )
    )
)
{
    private readonly string[] origins = origins;
    private readonly IFeature<CorsPolicy>[] features = features;

    /// <summary>
    /// Websites that may call with every method and header.
    /// </summary>
    public AllowedOrigins(params string[] origins) : this(origins, features: [])
    { }

    /// <summary>
    /// The given allowed origins with more features.
    /// </summary>
    public AllowedOrigins(AllowedOrigins allowedOrigins, params IFeature<CorsPolicy>[] features) : this(
        allowedOrigins.origins,
        [.. allowedOrigins.features, .. features]
    )
    { }

    private static string[] OriginsOrThrow(string[] names) =>
        names.Length > 0
            ? [.. new NormalizedOrigins(names)]
            : throw new InvalidOperationException(
                $"The {nameof(AllowedOrigins)} name no website. They need one, such as https://shop.example."
            );

    private static CorsPolicy Policy(IServiceProvider services, IFeature<CorsPolicy>[] features)
    {
        var policy =
            new CorsPolicyBuilder(
                services
                    .GetKeyedServices<string>(typeof(AllowedOrigins))
                    .ToArray()
            ).AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials()
                .WithExposedHeaders(
                    services
                        .GetKeyedServices<string>(typeof(RequestLimit))
                        .ToArray()
                ).Build();
        new JoinedFeature<CorsPolicy>(features)
            .Configure(
                policy,
                services.GetRequiredService<IHostEnvironment>()
            );
        return policy;
    }

    private static void AddVary(WebApplication app) =>
        app.Use((HttpContext request, RequestDelegate next) =>
            {
                request.Response.OnStarting(() =>
                {
                    NameOriginInVary(request.Response.Headers);
                    return Task.CompletedTask;
                });
                return next(request);
            }
        );

    private static void NameOriginInVary(IHeaderDictionary headers)
    {
        if (
            headers
                .GetCommaSeparatedValues("Vary")
                .Contains("Origin", StringComparer.OrdinalIgnoreCase) is false
        )
            headers.Append("Vary", "Origin");
    }
}

/// <summary>
/// Smarts that set an option of allowed origins.
/// </summary>
public static partial class AllowedOriginsSmarts
{
    /// <summary>
    /// Allowed origins whose pages call without the login cookie.
    /// </summary>
    public static AllowedOrigins WithoutCookies(this AllowedOrigins origins) =>
        new AllowedOrigins(origins, new NoCookies());
}
