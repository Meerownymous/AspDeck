using System.Collections;

namespace AspDeck.LogLine;

/// <summary>
/// Names and values that log states hold, the text pattern of a line included.
/// </summary>
// Empty for a state without names.
public sealed class LogStateValues(params object[] states) : IEnumerable<KeyValuePair<string, object>>
{
    public IEnumerator<KeyValuePair<string, object>> GetEnumerator() =>
        states
            .OfType<IEnumerable<KeyValuePair<string, object>>>()
            .SelectMany(values => values)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
