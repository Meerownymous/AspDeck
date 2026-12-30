namespace AspDeck;

/// <summary>
/// Job to do now, and how many times it has failed.
/// </summary>
public sealed record DueJob<TJob>(TJob Job, int FailedTries);
