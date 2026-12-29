using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol, host and IP address of each request, from the X-Forwarded headers of a proxy.
/// </summary>
// Without a change by the function, only a proxy on the same machine counts.
// If the function empties both lists of proxies, every sender counts.
// A host outside the setting AllowedHosts is ignored.
// ASPNETCORE_FORWARDEDHEADERS_ENABLED has no effect beside it.
// It throws as it is configured if the app has another one.
public sealed class ForwardedAddress(string name, Action<ForwardedHeadersOptions> configure) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "headers of a proxy",
        name,
        new AsIngredient(
            Place.ReverseProxy,
            app =>
            {
                app.Configuration["FORWARDEDHEADERS_ENABLED"] = "false";
                var options =
                    new ForwardedHeadersOptions
                    {
                        ForwardedHeaders =
                            ForwardedHeaders.XForwardedFor
                            | ForwardedHeaders.XForwardedProto
                            | ForwardedHeaders.XForwardedHost,
                        AllowedHosts =
                            app.Services
                                .GetRequiredService<IOptions<HostFilteringOptions>>()
                                .Value
                                .AllowedHosts
                    };
                configure(options);
                app.UseWhen(
                    request => NamesNoProxy(options) || HasSenderAddress(request),
                    forwarded => forwarded.UseForwardedHeaders(options)
                );
            }
        )
    )
)
{
    private static bool NamesNoProxy(ForwardedHeadersOptions options) =>
        options.KnownIPNetworks.Count + options.KnownProxies.Count == 0;

    private static bool HasSenderAddress(HttpContext request) => request.Connection.RemoteIpAddress is { };
}
