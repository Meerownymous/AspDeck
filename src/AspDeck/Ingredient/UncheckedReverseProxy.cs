using Microsoft.AspNetCore.HttpOverrides;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol and IP address of the visitor, taken from the headers of any sender.
/// </summary>
// Anyone who can reach the app without going through its proxy can forge both. The last entry of each header counts. The
// host is still the one in the Host header. It throws during configuration if the app has another one or a ReverseProxy.
public sealed class UncheckedReverseProxy() : IngredientEnvelope(
    new ForwardedAddress(
        nameof(UncheckedReverseProxy),
        options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
        }
    )
);
