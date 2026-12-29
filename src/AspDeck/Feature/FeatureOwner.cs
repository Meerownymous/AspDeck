namespace AspDeck.Feature;

/// <summary>
/// Piece of an app that takes features for these options, known by its name.
/// </summary>
// A service with this key is a feature for this piece alone.
public sealed record FeatureOwner<TOptions>(string Name);
