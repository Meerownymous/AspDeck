namespace Shop;

/// <summary>
/// Refusal of a count below one or above the stock.
/// </summary>
public sealed record RefusedCount(int Count, int Stock);
