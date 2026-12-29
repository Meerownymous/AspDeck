namespace AspDeck.Feature;

/// <summary>
/// Feature that gives failed work one more try behind each pause.
/// </summary>
// The function gets the exception of the latest try.
// After the third failure the third pause counts, whatever the exceptions before were.
public sealed class Retries(Func<Exception, IEnumerable<TimeSpan>> failureAsPauses)
    : FeatureEnvelope<IList<Func<Exception, IEnumerable<TimeSpan>>>>((rules, _) => rules.Add(failureAsPauses))
{
    /// <summary>
    /// The same pauses behind every exception.
    /// </summary>
    public Retries(IEnumerable<TimeSpan> pauses) : this(_ => pauses)
    { }
}
