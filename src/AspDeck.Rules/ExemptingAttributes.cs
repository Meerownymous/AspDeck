using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Attributes that keep ASP.NET from validating a value: SkipValidation, or one for a service.
/// </summary>
public sealed class ExemptingAttributes(IEnumerable<AttributeData> attributes) : IEnumerable<AttributeData>
{
    public IEnumerator<AttributeData> GetEnumerator() =>
        attributes
            .Where(attribute =>
                attribute.AttributeClass is
                {
                    Name: "SkipValidationAttribute" or "FromServicesAttribute" or "FromKeyedServicesAttribute"
                }
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
