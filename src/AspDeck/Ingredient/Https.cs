using AspDeck.Feature;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that redirects each request over HTTP to HTTPS, and tells browsers to stay there.
/// </summary>
// Routes in an Unredirected answer over HTTP too. Browsers stay with HTTPS for 30 days, unless an HstsMaxAge sets another
// time. On localhost, 127.0.0.1 and [::1], browsers aren't told to stay. It redirects to the port in the setting HTTPS_PORT,
// otherwise to the lowest HTTPS port of the app, otherwise to 443. If neither of the first two gives a port, it logs a
// warning when the app starts, unless the app has a ForwardedAddress. It throws during configuration if the app has another
// one.
public sealed class Https(params IFeature<HstsOptions>[] features) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "redirect to HTTPS",
        nameof(Https),
        new JoinedIngredient(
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
            ),
            new StartWarning(
                $"The app listens on no HTTPS address and redirects requests over HTTP to port {STANDARD_PORT}. "
                + "The setting HTTPS_PORT names the port and ends this warning. "
                + $"Behind a proxy that takes HTTPS off, the app needs a {nameof(ReverseProxy)} "
                + $"or an {nameof(UncheckedReverseProxy)}, or it redirects forever.",
                services => HasPort(services) is false && HasProxy(services) is false
            )
        )
    )
)
{
    private const int STANDARD_PORT = 443;
    private const string EVERY_METHOD = "*";

    private readonly IFeature<HstsOptions>[] features = features;

    /// <summary>
    /// The given redirect with more features.
    /// </summary>
    public Https(Https https, params IFeature<HstsOptions>[] features) : this(
        [.. https.features, .. features]
    )
    { }

    private static bool HasProxy(IServiceProvider services) =>
        services
            .GetKeyedServices<string>(typeof(ForwardedAddress))
            .Any();

    private static bool HasPort(IServiceProvider services) =>
        NamedPort(services.GetRequiredService<IConfiguration>()) > 0
        || SecurePorts(
            services.GetRequiredService<IServer>()
                .Features
                .GetRequiredFeature<IServerAddressesFeature>()
                .Addresses
        ).Length > 0;

    private static int NamedPort(IConfiguration configuration) =>
        new ConfigurationSettings(configuration)
            .Value<ushort>("HTTPS_PORT", 0);

    private static void AddRedirect(WebApplication app)
    {
        var namedPort = NamedPort(app.Configuration);
        var portAfterStart = new Lazy<int>(() => NamedOrLowestPort(app, namedPort));
        app.Use(next =>
            {
                var openCalls = UnredirectedCalls(app.Services.GetRequiredService<EndpointDataSource>());
                return async request =>
                {
                    if (request.Request.IsHttps || IsOpen(request.Request, openCalls))
                        await next(request);
                    else
                        Redirect(
                            request,
                            HasStarted(app) ? portAfterStart.Value : NamedOrLowestPort(app, namedPort)
                        );
                };
            }
        );
    }

    private static HashSet<string> UnredirectedCalls(EndpointDataSource routes) =>
        routes.Endpoints
            .OfType<RouteEndpoint>()
            .Where(route =>
                route.Metadata
                    .GetOrderedMetadata<RedirectRule>()
                    .Any(rule => rule.AllowsRedirect is false)
            ).SelectMany(Calls)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static IEnumerable<string> Calls(RouteEndpoint route) =>
        route.Metadata
            .OfType<IHttpMethodMetadata>()
            .SelectMany(metadata => metadata.HttpMethods)
            .DefaultIfEmpty(EVERY_METHOD)
            .SelectMany(method => Calls(method, $"/{$"{route.RoutePattern.RawText}".Trim('/')}"));

    private static string[] Calls(string method, string path) => [$"{method} {path}", $"{method} {path}/"];

    private static bool IsOpen(HttpRequest request, HashSet<string> openCalls) =>
        openCalls.Contains($"{request.Method} {request.Path.Value}")
        || openCalls.Contains($"{EVERY_METHOD} {request.Path.Value}");

    private static bool HasStarted(WebApplication app) => app.Lifetime.ApplicationStarted.IsCancellationRequested;

    private static int NamedOrLowestPort(WebApplication app, int namedPort) =>
        namedPort > 0
            ? namedPort
            : SecurePorts(app.Urls)
                .DefaultIfEmpty(STANDARD_PORT)
                .Min();

    private static int[] SecurePorts(ICollection<string> urls) =>
        urls
            .Select(BindingAddress.Parse)
            .Where(address => address.Scheme.Equals("https", StringComparison.OrdinalIgnoreCase))
            .Where(address => !address.IsNamedPipe)
            .Select(address => address.Port)
            .Where(port => port > 0)
            .ToArray();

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

/// <summary>
/// Smarts that set an option of a redirect to HTTPS.
/// </summary>
public static partial class HttpsSmarts
{
    /// <summary>
    /// Redirect that tells browsers to stay with HTTPS for the given time.
    /// </summary>
    // A time of zero lets them go back to HTTP.
    public static Https For(this Https https, TimeSpan span) =>
        new Https(https, new HstsMaxAge(span));

    /// <summary>
    /// Redirect that tells browsers to stay with HTTPS on every subdomain too.
    /// </summary>
    // Such a browser can no longer reach a subdomain without HTTPS.
    public static Https WithSubdomains(this Https https) =>
        new Https(https, new Subdomains());
}
