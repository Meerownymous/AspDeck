using System.Collections;

namespace AspDeck.Retry;

/// <summary>
/// No pauses, because there is only one try.
/// </summary>
public sealed class SingleTry : IEnumerable<TimeSpan>
{
    public IEnumerator<TimeSpan> GetEnumerator() =>
        Enumerable
            .Empty<TimeSpan>()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
