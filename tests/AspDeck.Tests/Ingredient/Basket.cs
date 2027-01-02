using System.Collections.Immutable;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Goods in lists and dictionaries of each kind.
/// </summary>
public sealed record Basket(
    string[]? Names = default,
    List<Good>? Goods = default,
    Dictionary<string, string>? Labels = default,
    IReadOnlyDictionary<string, IReadOnlyList<string>>? Shelves = default,
    string[][]? Rows = default,
    int[]? Counts = default,
    ImmutableArray<string> Tags = default,
    string?[]? Notes = default,
    int?[]? Weights = default,
    Dictionary<string, string?>? Hints = default,
    OwnNames? Own = default,
    NestedGroups? Groups = default
)
{
    /// <summary>
    /// Names that are set after construction.
    /// </summary>
    public IList<string> Later { get; set; } = [];
}
