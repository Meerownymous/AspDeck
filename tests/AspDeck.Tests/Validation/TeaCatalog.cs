using System.ComponentModel.DataAnnotations;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Settings of a shop, which break their own rule.
/// </summary>
public sealed record TeaCatalog([Range(1, 99)] int Count = 0);
