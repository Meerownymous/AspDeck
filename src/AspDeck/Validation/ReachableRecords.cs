using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Validation;

namespace AspDeck.Validation;

/// <summary>
/// Class or record, together with all those in its properties and lists, at any depth.
/// </summary>
// It skips the types that come with .NET and ASP.NET, and every record with SkipValidation.
[Experimental("ASP0029")]
public sealed class ReachableRecords(Type record, Func<Type, bool> isService) : IEnumerable<Type>
{
    public IEnumerator<Type> GetEnumerator()
    {
        var knownRecords = new HashSet<Type>();
        var openRecords = new Stack<Type>([record]);
        while (openRecords.TryPop(out var next))
            if (knownRecords.Add(next))
            {
                foreach (var neighbour in Neighbours(next))
                    openRecords.Push(neighbour);
                if (IsRecordOfApp(next))
                    yield return next;
            }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<Type> Neighbours(Type owner) =>
        IsRecordOfApp(owner)
            ? HeldRecords(owner)
            : new UnwrappedRecords(owner);

    private IEnumerable<Type> HeldRecords(Type owner) =>
        new Ancestry(owner)
            .SelectMany(level => new ValidatedProperties(level, isService))
            .Select(property => property.PropertyType)
            .Concat(
                owner
                    .GetCustomAttributes<JsonDerivedTypeAttribute>(false)
                    .Select(derived => derived.DerivedType)
            );

    private static bool IsRecordOfApp(Type value) =>
        new UnwrappedRecords(value)
            .Contains(value)
        && !value.IsDefined(typeof(SkipValidationAttribute), true)
        && (
            value.IsGenericType && value.GetGenericTypeDefinition() == typeof(KeyValuePair<,>)
            || !$"{value.Namespace}.".StartsWith("System.", StringComparison.Ordinal)
            && !$"{value.Namespace}.".StartsWith("Microsoft.", StringComparison.Ordinal)
        );
}
