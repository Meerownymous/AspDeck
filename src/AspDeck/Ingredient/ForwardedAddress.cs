using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol, host and IP address of each request, taken from the X-Forwarded headers of a proxy.
/// </summary>
// Unless the function changes it, only a proxy on the same machine is trusted. If the function empties both lists of
// proxies, every sender is trusted. A host that isn't in the setting AllowedHosts is ignored. It switches
// ASPNETCORE_FORWARDEDHEADERS_ENABLED off, and logs a warning when the app starts if it was on. It throws during
// configuration if the app has another one.
public sealed class ForwardedAddress(string name, Action<ForwardedHeadersOptions> configure) : IngredientEnvelope(
    new OnePerPurposeIngredient(
        "headers of a proxy",
        name,
        new JoinedIngredient(
            new AsIngredient(
                builder => builder.Services.AddKeyedSingleton<string>(typeof(ForwardedAddress), name),
                Place.ReverseProxy,
                app =>
                {
                    SwitchOffVariable(app.Configuration);
                    AddHeaders(app, configure);
                }
            ),
            new StartWarning(
                $"The variable ASPNETCORE_FORWARDEDHEADERS_ENABLED is on and has no effect beside the {name}, "
                + "for it would believe every sender. Remove it to end this warning.",
                services => services.GetRequiredService<IConfiguration>()[SWITCH] == SWITCHED_OFF
            )
        )
    )
)
{
    private const string SWITCH = "FORWARDEDHEADERS_ENABLED";
    private const string SWITCHED_OFF = $"switched off by {nameof(ForwardedAddress)}";

    private static void SwitchOffVariable(IConfiguration configuration) =>
        configuration[SWITCH] =
            "true".Equals(configuration[SWITCH], StringComparison.OrdinalIgnoreCase)
                ? SWITCHED_OFF
                : "false";

    private static void AddHeaders(WebApplication app, Action<ForwardedHeadersOptions> configure)
    {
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

    private static bool NamesNoProxy(ForwardedHeadersOptions options) =>
        options.KnownIPNetworks.Count + options.KnownProxies.Count == 0;

    private static bool HasSenderAddress(HttpContext request) => request.Connection.RemoteIpAddress is { };
}
