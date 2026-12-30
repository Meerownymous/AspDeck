namespace AspDeck.Feature;

/// <summary>
/// Feature that says how many jobs of one kind may run at once.
/// </summary>
// Above one, their order is not kept.
public sealed class Parallelism(int maxJobsAtOnce) : FeatureEnvelope<IList<int>>((limits, _) => limits.Add(maxJobsAtOnce));
