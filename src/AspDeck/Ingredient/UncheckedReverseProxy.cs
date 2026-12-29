using Microsoft.AspNetCore.HttpOverrides;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol and IP address of the visitor, from the headers of any sender.
/// </summary>
// Whoever reaches the app past its proxy can forge both.
// The last entry of each header counts.
// The host stays the one in the header Host.
// It throws as it is configured if the app has another one, or a ReverseProxy.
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
