namespace AspDeck.Feature;

/// <summary>
/// Feature that says how many jobs of one kind may run at the same time.
/// </summary>
// If more than one may run, the jobs don't keep their order.
public sealed class Parallelism(int maxJobsAtOnce) : FeatureEnvelope<IList<int>>((limits, _) => limits.Add(maxJobsAtOnce));
