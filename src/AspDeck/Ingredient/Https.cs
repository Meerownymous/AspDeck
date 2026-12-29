using AspDeck.Feature;
using AspDeck.Setting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that redirects each request over HTTP to HTTPS, and tells browsers to stay there.
/// </summary>
// Browsers stay for 30 days. On localhost, 127.0.0.1 and [::1] they are told nothing.
// It leads to the port in the setting HTTPS_PORT, else to the lowest HTTPS port of the app, else to 443.
// It throws as it is configured if the app has another one.
public sealed class Https(params IFeature<HstsOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "redirect to HTTPS",
        nameof(Https),
        new AsIngredient(
            builder =>
                builder.Services.AddHsts(options =>
                    new JoinedFeature<HstsOptions>(features)
                        .Configure(options, builder.Environment)
                ),
            Place.Https,
            app =>
            {
                app.UseHsts();
                AddRedirect(app);
            }
        )
    )
)
{
    private const int STANDARD_PORT = 443;

    private static void AddRedirect(WebApplication app)
    {
        var namedPort =
            new ConfigurationSettings(app.Configuration)
                .Value<ushort>("HTTPS_PORT", 0);
        var portAfterStart = new Lazy<int>(() => NamedOrLowestPort(app, namedPort));
        app.Use(async (HttpContext request, RequestDelegate next) =>
            {
                if (request.Request.IsHttps)
                    await next(request);
                else
                    Redirect(
                        request,
                        HasStarted(app) ? portAfterStart.Value : NamedOrLowestPort(app, namedPort)
                    );
            }
        );
    }

    private static bool HasStarted(WebApplication app) => app.Lifetime.ApplicationStarted.IsCancellationRequested;

    private static int NamedOrLowestPort(WebApplication app, int namedPort) =>
        namedPort > 0 ? namedPort : LowestPortOrStandard(app);

    private static int LowestPortOrStandard(WebApplication app)
    {
        var ports =
            app.Urls
                .Select(BindingAddress.Parse)
                .Where(address => address.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
                .Where(address => !address.IsNamedPipe)
                .Select(address => address.Port)
                .Where(port => port > 0)
                .ToArray();
        if (ports.Length == 0)
            app.Services
                .GetRequiredService<ILogger<Https>>()
                .LogWarning(
                    "The app listens on no HTTPS address and redirects requests over HTTP to port {Port}. "
                    + "The setting HTTPS_PORT names the port and ends this warning. "
                    + "Behind a proxy that takes HTTPS off, the app needs a {ReverseProxy} or an {UncheckedReverseProxy}, "
                    + "or it redirects forever.",
                    STANDARD_PORT,
                    nameof(ReverseProxy),
                    nameof(UncheckedReverseProxy)
                );
        return
            ports
                .DefaultIfEmpty(STANDARD_PORT)
                .Min();
    }

    private static void Redirect(HttpContext request, int port)
    {
        request.Response.StatusCode = StatusCodes.Status307TemporaryRedirect;
        request.Response.Headers.Location =
            UriHelper.BuildAbsolute(
                "https",
                SecureHost(request.Request.Host.Host, port),
                request.Request.PathBase,
                request.Request.Path,
                request.Request.QueryString
            );
    }

    private static HostString SecureHost(string host, int port) =>
        port == STANDARD_PORT ? new(host) : new(host, port);
}
