using System.Reflection;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Http;

/// <summary>
/// Metadata of a request value that has another name than its parameter.
/// </summary>
public sealed class NamedBindingMetadata(string name, ParameterInfo parameter) : IParameterBindingMetadata
{
    public string Name => name;

    public bool HasTryParse => true;

    public bool HasBindAsync => false;

    public ParameterInfo ParameterInfo => parameter;

    public bool IsOptional => parameter.HasDefaultValue;
}
