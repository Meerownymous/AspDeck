using AspDeck.Feature;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Feature that asks a provider for the phone number of a user.
/// </summary>
public sealed class PhoneAskingFeature() : FeatureEnvelope<OpenIdConnectOptions>(
    (options, _) => options.Scope.Add("phone")
);
