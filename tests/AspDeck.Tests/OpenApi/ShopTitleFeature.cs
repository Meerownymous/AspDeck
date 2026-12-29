using AspDeck.Feature;
using Microsoft.AspNetCore.OpenApi;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Feature that gives a description the title Shop.
/// </summary>
public sealed class ShopTitleFeature() : FeatureEnvelope<OpenApiOptions>((options, _) =>
    options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Shop";
            return Task.CompletedTask;
        }
    )
);
