namespace AspDeck.Tests.LogLine;

/// <summary>
/// Order with the customer who sent it.
/// </summary>
public sealed record CustomerOrder(int Number, Customer Customer);
