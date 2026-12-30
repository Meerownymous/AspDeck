namespace AspDeck.Feature;

/// <summary>
/// Feature that lets the servers of an app take turns at repeated work.
/// </summary>
public sealed class TurnTaking(ITurns turns) : FeatureEnvelope<IList<ITurns>>((allTurns, _) => allTurns.Add(turns));
