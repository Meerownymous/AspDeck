using System.Collections;

namespace AspDeck;

/// <summary>
/// The given value, if it is of the wanted class, or nothing.
/// </summary>
public sealed class ValuesOfClass<TValue, TWanted>(TValue value) : IEnumerable<TWanted>
{
    public IEnumerator<TWanted> GetEnumerator()
    {
#pragma warning disable SNIP1022_ClassQuestion
        if (value is TWanted wanted)
#pragma warning restore SNIP1022_ClassQuestion
            yield return wanted;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
