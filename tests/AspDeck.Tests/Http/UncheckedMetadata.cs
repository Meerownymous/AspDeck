using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Tests.Http;

/// <summary>
/// Metadata that turns off validation for an endpoint.
/// </summary>
public sealed class UncheckedMetadata : IDisableValidationMetadata;
