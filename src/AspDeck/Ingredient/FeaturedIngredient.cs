using AspDeck.Feature;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient with further features.
/// </summary>
// They act behind those the ingredient has already.
// It throws as it is configured if nothing in the ingredient asks for such features by a FeatureOwner.
public sealed class FeaturedIngredient<TOptions>(
    string name,
    IIngredient inner,
    params IFeature<TOptions>[] features
) : IngredientEnvelope(
    builder =>
    {
        var earlierServices = builder.Services.ToHashSet();
        inner.Configure(builder);
        foreach (
            var owner in
            OwnersOrThrow(
                name,
                builder.Services.Except(earlierServices)
            )
        )
            foreach (var feature in features)
                builder.Services.AddKeyedSingleton<IFeature<TOptions>>(owner, feature);
    },
    inner.Configure
)
{
    private static FeatureOwner<TOptions>[] OwnersOrThrow(string name, IEnumerable<ServiceDescriptor> addedServices)
    {
        var owners =
            addedServices
                .Where(service => service.ServiceType == typeof(FeatureOwner<TOptions>))
                .Select(service => service.ImplementationInstance)
                .OfType<FeatureOwner<TOptions>>()
                .ToArray();
        return
            owners.Length > 0
                ? owners
                : throw new InvalidOperationException(
                    $"{name} changes nothing here, for what it stands around takes no such feature. "
                    + "Put it around the one it is made for."
                );
    }
}
