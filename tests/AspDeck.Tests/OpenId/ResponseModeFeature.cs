using AspDeck.Feature;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Feature that says how the provider sends its answer.
/// </summary>
public sealed class ResponseModeFeature(string mode) : FeatureEnvelope<OpenIdConnectOptions>(
    (options, _) => options.ResponseMode = mode
);
