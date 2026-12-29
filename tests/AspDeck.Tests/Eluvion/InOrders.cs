using Eluvion.Effect;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Order saved among the given ones.
/// </summary>
public sealed class InOrders(IOrders orders) : EffectEnvelope<Order>(orders.Save);
