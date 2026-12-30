using System.Collections;
using Microsoft.CodeAnalysis;

namespace AspDeck.Rules;

/// <summary>
/// Attributes of a property, with those of its parameter in a record.
/// </summary>
public sealed class PropertyAttributes(IPropertySymbol property) : IEnumerable<AttributeData>
{
    public IEnumerator<AttributeData> GetEnumerator() =>
        new[] { property.ContainingType }
            .Where(owner => owner.IsRecord)
            .SelectMany(record => record.InstanceConstructors)
            .SelectMany(constructor => constructor.Parameters)
            .Where(parameter => string.Equals(parameter.Name, property.Name, StringComparison.OrdinalIgnoreCase))
            .SelectMany(parameter => parameter.GetAttributes())
            .Concat(property.GetAttributes())
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
