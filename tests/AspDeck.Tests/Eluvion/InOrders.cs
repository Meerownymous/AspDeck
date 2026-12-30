using Eluvion.Effect;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Saves an order.
/// </summary>
public sealed class InOrders(IOrders orders) : EffectEnvelope<Order>(orders.Save);
