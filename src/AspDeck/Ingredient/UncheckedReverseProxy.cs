using Microsoft.AspNetCore.HttpOverrides;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol and IP address of the visitor, taken from the headers of any sender.
/// </summary>
// Anyone who can reach the app without its proxy can forge both.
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
