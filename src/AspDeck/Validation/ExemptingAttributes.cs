using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Validation;

namespace AspDeck.Validation;

/// <summary>
/// Attributes that exempt a value from validation: SkipValidation, JsonIgnore, or one that marks a service.
/// </summary>
[Experimental("ASP0029")]
public sealed class ExemptingAttributes(IEnumerable<Attribute> attributes) : IEnumerable<object>
{
    public IEnumerator<object> GetEnumerator() =>
        attributes
            .OfType<SkipValidationAttribute>()
            .Concat<object>(attributes.OfType<FromKeyedServicesAttribute>())
            .Concat(attributes.OfType<IFromServiceMetadata>())
            .Concat(
                attributes
                    .OfType<JsonIgnoreAttribute>()
                    .Where(ignored => ignored.Condition is JsonIgnoreCondition.Always or JsonIgnoreCondition.WhenReading)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
