using Microsoft.CodeAnalysis;

namespace AspDeck.Snippers;

/// <summary>Part of a path that several routes begin with, and the path of the second one.</summary>
public sealed record SharedPart(string Text, int Routes, Location SecondPath);
