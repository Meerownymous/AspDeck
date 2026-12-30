using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace AspDeck.Validation;

/// <summary>
/// Properties that a class or record declares and whose values can be validated.
/// </summary>
// A property that computes its value is included if it has its own rule. Two properties with the same name are left out,
// for example when one hides another from its base class.
[Experimental("ASP0029")]
public sealed class ValidatedProperties(Type record, Func<Type, bool> isService) : IEnumerable<PropertyInfo>
{
    public IEnumerator<PropertyInfo> GetEnumerator() =>
        record
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .GroupBy(property => property.Name)
            .Where(namesakes => namesakes.Count() == 1)
            .SelectMany(namesakes => namesakes)
            .Where(property =>
                IsReadable(property)
                && (HasRules(property) || property.DeclaringType == record && HoldsValue(property))
                && !IsExempt(property)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool IsReadable(PropertyInfo property) =>
        property.GetMethod is { IsPublic: true }
        && property.GetIndexParameters().Length == 0;

    private bool HasRules(PropertyInfo property) =>
        new PropertyRules(record, property)
            .Any();

    private bool HoldsValue(PropertyInfo property) =>
        property.CanWrite
        || property.GetMethod is { } getter && getter.IsDefined(typeof(CompilerGeneratedAttribute))
        || new NamesakeParameters(record, property)
            .Any();

    private bool IsExempt(PropertyInfo property) =>
        new UnwrappedRecords(property.PropertyType)
            .Any(isService)
        || new ExemptingAttributes(
            new NamesakeParameters(record, property)
                .SelectMany(parameter => parameter.GetCustomAttributes())
                .Concat(property.GetCustomAttributes())
        ).Any();
}
