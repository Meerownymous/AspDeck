namespace AspDeck;

/// <summary>
/// Person or program that is logged in.
/// </summary>
// The id stays the same at every login with the same provider. If the login leaves out the name or the email, it is empty.
public sealed record User(Guid Id, string Name, string Email);
