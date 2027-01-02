namespace AspDeck;

/// <summary>
/// Person or program that is logged in.
/// </summary>
// The id stays the same at every login with the same provider.
public sealed record User(Guid Id, string Name, string Email);
