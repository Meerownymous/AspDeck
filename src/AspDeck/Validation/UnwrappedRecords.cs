using System.Collections;

namespace AspDeck.Validation;

/// <summary>
/// Class or record inside a list or a nullable value, or the given one itself.
/// </summary>
public sealed class UnwrappedRecords(Type list) : IEnumerable<Type>
{
    public IEnumerator<Type> GetEnumerator() =>
        list.GetInterfaces()
            .Append(list)
            .Where(contract =>
                list != typeof(string)
                && contract.IsGenericType
                && contract.GetGenericTypeDefinition() == typeof(IEnumerable<>)
            ).Select(contract => contract.GenericTypeArguments[0])
            .DefaultIfEmpty(
                Nullable.GetUnderlyingType(list) is { } value
                    ? value
                    : list
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
