using Eluvion;
using Replycate;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Refusal of an order for more pieces than the shop has left.
/// </summary>
public readonly struct ShortageRefusal(int left) : IRefusal
{
    public object Content() => new { Left = left };
}
