using AspDeck.Validation;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Validation;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 400 to a value that breaks a rule of its record or parameter, such as a Range.
/// </summary>
// The app's own resolvers come before the ones it adds.
public sealed class ParameterValidation() : IngredientEnvelope(
    new AsIngredient(builder =>
        builder.Services
            .AddOptions<ValidationOptions>()
            .PostConfigure<IOptions<JsonOptions>, IServiceProvider>((validation, json, services) =>
            {
                if (validation.MaxDepth == new ValidationOptions().MaxDepth)
                    validation.MaxDepth = JsonDepth(json.Value);
#pragma warning disable ASP0029
                validation.Resolvers.Insert(0, new KeyedServiceInfoResolver());
                validation.Resolvers.Add(
                    new RuleFindingInfoResolver(record =>
                        services.GetService<IServiceProviderIsService>() is { } known
                        && known.IsService(record)
                        && !IsEnumerable(record)
                    )
                );
#pragma warning restore ASP0029
            })
    )
)
{
    private const int JSON_DEPTH = 64;

    private static bool IsEnumerable(Type value) =>
        value.IsGenericType
        && value.GetGenericTypeDefinition() == typeof(IEnumerable<>);

    private static int JsonDepth(JsonOptions options) =>
        options.SerializerOptions.MaxDepth == 0
            ? JSON_DEPTH
            : options.SerializerOptions.MaxDepth;
}
