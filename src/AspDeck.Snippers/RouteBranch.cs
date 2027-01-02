using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Route in a tree, with the first part of its path and the routes inside it.</summary>
// A route without a path of its own has no first part. If it has no routes inside it either, nobody knows its path.
public sealed record RouteBranch(string FirstPart, Location Path, RouteBranch[] Inner);
