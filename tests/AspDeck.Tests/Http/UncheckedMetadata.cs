using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Tests.Http;

/// <summary>
/// Metadata of an endpoint without validation.
/// </summary>
public sealed class UncheckedMetadata : IDisableValidationMetadata;
