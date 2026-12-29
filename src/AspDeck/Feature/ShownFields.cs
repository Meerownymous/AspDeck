using AspDeck.Ingredient;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Feature;

/// <summary>
/// Feature that writes a value of one kind to the log as the function shows it.
/// </summary>
// The log has [redacted] if the function throws.
public sealed class ShownFields<T>(Func<T, object> valueAsShown) : FeatureEnvelope<IServiceCollection>(
    (services, _) =>
        services.AddKeyedSingleton<Func<object[], ILookup<object, object>>>(
            typeof(RedactedLog),
            values => ShownValues(values, valueAsShown)
        )
) where T : notnull
{
    private static ILookup<object, object> ShownValues(object[] values, Func<T, object> valueAsShown) =>
        values
            .OfType<T>()
            .ToLookup<T, object, object>(
                value => value,
                value => ShownOrRedacted(value, valueAsShown),
                typeof(T).IsValueType ? EqualityComparer<object>.Default : ReferenceEqualityComparer.Instance
            );

    private static object ShownOrRedacted(T value, Func<T, object> valueAsShown)
    {
        object shown = "[redacted]";
        try
        {
            shown = valueAsShown(value);
        }
        catch
        { }
        return shown;
    }
}
