namespace Shop;

/// <summary>
/// Mail about an order.
/// </summary>
public sealed record Mail(Guid OrderId, string To, string Text);
