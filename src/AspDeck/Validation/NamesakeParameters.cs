using System.Collections;
using System.Reflection;

namespace AspDeck.Validation;

/// <summary>
/// Constructor parameters of a class or record that fill one of its properties.
/// </summary>
// The longest constructor comes first.
public sealed class NamesakeParameters(Type record, PropertyInfo property) : IEnumerable<ParameterInfo>
{
    public IEnumerator<ParameterInfo> GetEnumerator() =>
        record
            .GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Select(constructor => constructor.GetParameters())
            .OrderByDescending(parameters => parameters.Length)
            .SelectMany(parameters => parameters)
            .Where(parameter =>
                parameter.ParameterType == property.PropertyType
                && string.Equals(parameter.Name, property.Name, StringComparison.OrdinalIgnoreCase)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
