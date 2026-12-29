using System.Collections;

namespace AspDeck.Retry;

/// <summary>
/// No pause, as no further try follows the first one.
/// </summary>
public sealed class SingleTry : IEnumerable<TimeSpan>
{
    public IEnumerator<TimeSpan> GetEnumerator() =>
        Enumerable
            .Empty<TimeSpan>()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
