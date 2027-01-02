namespace AspDeck.Feature;

/// <summary>
/// Feature that says how many jobs of one kind may run at the same time.
/// </summary>
public sealed class Parallelism(int maxJobsAtOnce) : FeatureEnvelope<IList<int>>((limits, _) => limits.Add(maxJobsAtOnce));
