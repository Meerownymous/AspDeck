using System.Collections;

namespace AspDeck.OpenApi;

/// <summary>
/// Names that each get a number if they came before: Shop, Shop2.
/// </summary>
public sealed class UniqueNames(IEnumerable<string> names) : IEnumerable<string>
{
    public IEnumerator<string> GetEnumerator()
    {
        var takenNames = new HashSet<string>();
        foreach (var name in names)
        {
            var freeName =
                Enumerable.Range(2, takenNames.Count + 1)
                    .Select(number => $"{name}{number}")
                    .Prepend(name)
                    .First(candidate => takenNames.Contains(candidate) is false);
            takenNames.Add(freeName);
            yield return freeName;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
