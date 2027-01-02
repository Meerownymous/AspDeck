using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Http;

/// <summary>
/// Metadata of a request value that has another name than its parameter.
/// </summary>
public sealed record NamedBindingMetadata(string Name, ParameterInfo ParameterInfo) : IParameterBindingMetadata
{
    public bool HasTryParse => true;

    public bool HasBindAsync => false;

    public bool IsOptional => ParameterInfo.HasDefaultValue;
}
