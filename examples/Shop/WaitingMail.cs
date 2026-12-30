namespace Shop;

/// <summary>
/// Email to send when it is due.
/// </summary>
public sealed record WaitingMail(Mail Mail, int FailedTries, DateTimeOffset DueAt);
