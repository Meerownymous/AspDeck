using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that lets a browser ask whether a file is still the same each time it needs one.
/// </summary>
public sealed class RevalidatedFiles() : FeatureEnvelope<StaticFileOptions>((options, _) =>
    {
        var inner = options.OnPrepareResponse;
        options.OnPrepareResponse = answer =>
        {
            inner(answer);
            answer.Context
                .Response
                .Headers
                .CacheControl = "no-cache";
        };
    }
);
