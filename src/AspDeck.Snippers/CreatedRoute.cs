using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Route that code creates, with the first part of its path and the routes it takes.</summary>
// A route without a path of its own has no first part. A route of an app has a class and takes no routes.
public sealed record CreatedRoute(
    SyntaxNode Creation,
    string FirstPart,
    Location Path,
    SyntaxNode[] Inner,
    string ClassName
);
