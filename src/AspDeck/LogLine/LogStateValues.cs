using System.Collections;

namespace AspDeck.LogLine;

/// <summary>
/// Names and values in log states, including the text pattern of a line.
/// </summary>
// A state without names adds nothing.
public sealed class LogStateValues(params object[] states) : IEnumerable<KeyValuePair<string, object>>
{
    public IEnumerator<KeyValuePair<string, object>> GetEnumerator() =>
        states
            .OfType<IEnumerable<KeyValuePair<string, object>>>()
            .SelectMany(values => values)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
