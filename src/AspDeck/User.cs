namespace AspDeck;

/// <summary>
/// Person or program that is logged in.
/// </summary>
// The id stays the same at every login with one provider. A name or an email the login leaves out is empty.
public sealed record User(Guid Id, string Name, string Email);
