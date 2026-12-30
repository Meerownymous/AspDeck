using System.Collections;

namespace AspDeck.Validation;

/// <summary>
/// Class or record with its interfaces and base classes.
/// </summary>
public sealed class Ancestry(Type record) : IEnumerable<Type>
{
    public IEnumerator<Type> GetEnumerator()
    {
        for (var level = record; level is { }; level = level.BaseType)
            yield return level;
        foreach (var contract in record.GetInterfaces())
            yield return contract;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
