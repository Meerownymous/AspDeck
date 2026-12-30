using System.Collections;

namespace AspDeck.Validation;

/// <summary>
/// What a list or a nullable value holds, or the given class or record itself.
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
