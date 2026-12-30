using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Tea of an order.
/// </summary>
public sealed record OrderedTea([MinLength(3)] string Name);
