namespace Shop;

/// <summary>
/// Mail to send once it is due.
/// </summary>
public sealed record WaitingMail(Mail Mail, int FailedTries, DateTimeOffset DueAt);
