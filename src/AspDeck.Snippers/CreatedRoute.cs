using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Route that code creates, with the first part of its path and the routes it takes.</summary>
// Without a path of its own, its first part is empty.
public sealed record CreatedRoute(
    SyntaxNode Creation,
    string FirstPart,
    Location Path,
    SyntaxNode[] Inner,
    string ClassName
);
