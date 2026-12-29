namespace AspDeck;

/// <summary>
/// Source that knows the roles of users.
/// </summary>
public interface IRoleSource
{
    /// <summary>
    /// Roles this user has now.
    /// </summary>
    Task<string[]> Roles(User user, CancellationToken cancel = default);
}
