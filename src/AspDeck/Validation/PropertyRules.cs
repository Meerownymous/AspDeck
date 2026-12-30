using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace AspDeck.Validation;

/// <summary>
/// Validation rules on a property and on the constructor parameter that fills it.
/// </summary>
// Rules that a base class puts on the same property are not included.
public sealed class PropertyRules(Type record, PropertyInfo property) : IEnumerable<ValidationAttribute>
{
    public IEnumerator<ValidationAttribute> GetEnumerator() =>
        new[] { property }
            .Where(known => known.DeclaringType == record)
            .SelectMany(known => known.GetCustomAttributes<ValidationAttribute>(false))
            .Concat(
                new NamesakeParameters(record, property)
                    .Select(parameter =>
                        parameter
                            .GetCustomAttributes<ValidationAttribute>()
                            .ToArray()
                    ).Where(rules => rules.Length > 0)
                    .Take(1)
                    .SelectMany(rules => rules)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
