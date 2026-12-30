using System.Collections;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace AspDeck.Validation;

/// <summary>
/// Validation rules at a property and at the constructor parameter that fills it.
/// </summary>
// A rule that a base class has at the same property is not among them.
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
