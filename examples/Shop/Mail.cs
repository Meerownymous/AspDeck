namespace Shop;

/// <summary>
/// Email about an order.
/// </summary>
public sealed record Mail(Guid OrderId, string To, string Text);
