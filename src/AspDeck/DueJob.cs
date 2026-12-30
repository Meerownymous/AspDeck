namespace AspDeck;

/// <summary>
/// Job to do now, and how many tries at it have failed.
/// </summary>
public sealed record DueJob<TJob>(TJob Job, int FailedTries);
