using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Route in a tree, with the first part of its path and the routes inside it.</summary>
// Without a path of its own, its first part is empty.
public sealed record RouteBranch(string FirstPart, Location Path, RouteBranch[] Inner);
