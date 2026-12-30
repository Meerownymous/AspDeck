using Microsoft.AspNetCore.Builder;

namespace AspDeck.Feature;

/// <summary>
/// Feature that makes a browser check whether a file has changed each time it needs it.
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
